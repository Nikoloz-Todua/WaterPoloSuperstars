using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ToduStudios.WaterPolo.Tests
{
    /// <summary>
    /// Compares a candidate pose dataset against a baseline and records every regression.
    /// The baseline is the accepted <c>Before</c> capture; it is a reference for "no worse
    /// than the mesh that is currently in production", not a claim that the reference
    /// anatomy is ideal.
    ///
    /// Tolerances are representational, not anatomical: a metric may only differ from the
    /// baseline by less than one unit of the precision the recorder writes. Nothing here
    /// invents an acceptance target such as "the area ratio must reach 0.9".
    /// </summary>
    internal static class AnatomicalGate
    {
        /// <summary><c>hip_area_min</c> is recorded with <c>F5</c>.</summary>
        public const double AreaResolution = 1e-5;

        /// <summary><c>max_hip_vertex_step_m</c> is recorded with <c>F6</c>.</summary>
        public const double StepResolution = 1e-6;

        public static RegressionReport Compare(PoseDataset baseline, PoseDataset candidate)
        {
            var report = new RegressionReport(baseline, candidate);

            if (!baseline.IsStructurallyValid)
                report.Coverage.Add("Baseline dataset is not structurally valid: " + string.Join(" ", baseline.Errors));
            if (!candidate.IsStructurallyValid)
                report.Coverage.Add("Candidate dataset is not structurally valid: " + string.Join(" ", candidate.Errors));

            foreach (string pose in baseline.Poses.Where(pose => !candidate.HasPose(pose)))
                report.Coverage.Add($"Candidate is missing the baseline pose '{pose}'.");
            foreach (string pose in candidate.Poses.Where(pose => !baseline.HasPose(pose)))
                report.Coverage.Add($"Candidate introduces the unbaselined pose '{pose}'.");

            foreach (string pose in baseline.Poses.Where(candidate.HasPose))
            {
                report.PosesCompared++;

                double baselineArea = baseline.MinArea(pose);
                double candidateArea = candidate.MinArea(pose);
                if (candidateArea < baselineArea - AreaResolution)
                {
                    report.Area.Add(Invariant($"'{pose}': hip_area_min {baselineArea:F5} -> {candidateArea:F5} ({(candidateArea - baselineArea) / baselineArea * 100d:F1}%)."));
                }

                int baselineCompressed = baseline.CompressedSum(pose);
                int candidateCompressed = candidate.CompressedSum(pose);
                if (candidateCompressed > baselineCompressed)
                {
                    report.Compression.Add(Invariant($"'{pose}': hip_below_35pct {baselineCompressed} -> {candidateCompressed} (+{candidateCompressed - baselineCompressed} compressed triangles)."));
                }

                double baselineStep = baseline.MeanStep(pose);
                double candidateStep = candidate.MeanStep(pose);
                if (candidateStep > baselineStep + StepResolution)
                {
                    report.Displacement.Add(Invariant($"'{pose}': mean max_hip_vertex_step_m {baselineStep:F6} -> {candidateStep:F6} (+{(candidateStep - baselineStep) * 1000d:F3} mm per frame)."));
                }
            }

            return report;
        }

        static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }

    internal sealed class RegressionReport
    {
        public readonly PoseDataset Baseline;
        public readonly PoseDataset Candidate;
        public readonly List<string> Coverage = new List<string>();
        public readonly List<string> Area = new List<string>();
        public readonly List<string> Compression = new List<string>();
        public readonly List<string> Displacement = new List<string>();

        public int PosesCompared;

        public RegressionReport(PoseDataset baseline, PoseDataset candidate)
        {
            Baseline = baseline;
            Candidate = candidate;
        }

        public IEnumerable<string> All => Coverage.Concat(Area).Concat(Compression).Concat(Displacement);

        public int TotalFindings => Coverage.Count + Area.Count + Compression.Count + Displacement.Count;

        public bool Accepted => TotalFindings == 0;

        public string Describe()
        {
            if (Accepted)
                return $"{Candidate.Describe()} is accepted: {PosesCompared} poses compared, no regression.";

            var lines = new List<string>
            {
                $"{Candidate.Describe()} is rejected: {TotalFindings} finding(s) across {PosesCompared} poses."
            };
            lines.AddRange(All.Select(finding => "  - " + finding));
            return string.Join("\n", lines);
        }
    }
}
