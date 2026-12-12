using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ToduStudios.WaterPolo.Tests
{
    /// <summary>
    /// One row of the pose-samples CSV written by
    /// <c>Tools/Verification/AnatomicalReconstructionVerification.Record</c>.
    /// Values are the recorded metric outputs, not re-measurements.
    /// </summary>
    internal sealed class PoseSample
    {
        public string Pose;
        public int Frame;
        public double TimeSeconds;
        public double LeftDegrees;
        public double RightDegrees;
        public double LeftWeight;
        public double RightWeight;
        public double HipAreaMin;
        public int HipBelow35Pct;
        public int HipAbove200Pct;
        public double MaxHipVertexStepMeters;
    }

    /// <summary>
    /// Read-only parser and structural validator for a pose-samples CSV.
    ///
    /// Metric definitions are taken from the recorder, not guessed:
    /// <list type="bullet">
    /// <item><c>hip_area_min</c> is the per-frame minimum, over hip-region triangles,
    /// of <c>Area(deformed) / Area(rest)</c>. The verifier's <c>Area</c> is the raw
    /// <c>Vector3.Cross(...).magnitude</c> (twice the geometric area); the constant
    /// factor cancels in the ratio. 1.0 means "unchanged from rest"; lower means
    /// the hip triangles collapsed.</item>
    /// <item><c>hip_below_35pct</c> counts hip triangles whose ratio is below 0.35.</item>
    /// <item><c>hip_above_200pct</c> counts hip triangles whose ratio is above 2.0.</item>
    /// <item><c>max_hip_vertex_step_m</c> is the largest distance any hip vertex moved
    /// since the previous frame; it is structurally 0 on frame 0.</item>
    /// </list>
    /// </summary>
    internal sealed class PoseDataset
    {
        /// <summary>Header written verbatim by the recorder's <c>state</c> list.</summary>
        public static readonly string[] Columns =
        {
            "pose", "frame", "time_s", "left_deg", "right_deg", "left_weight", "right_weight",
            "hip_area_min", "hip_below_35pct", "hip_above_200pct", "max_hip_vertex_step_m"
        };

        /// <summary>Poses sampled by <c>AthleteStudioCatalog.moves</c> when 33A.7A ran.</summary>
        public const int ExpectedPoseCount = 16;

        /// <summary><c>AnatomicalReconstructionVerification.Samples</c>.</summary>
        public const int ExpectedFrameCount = 32;

        /// <summary>The compression threshold baked into <c>hip_below_35pct</c>.</summary>
        public const double CompressionThreshold = 0.35;

        public string Path { get; private set; }
        public readonly List<PoseSample> Samples = new List<PoseSample>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Poses = new List<string>();

        public bool IsStructurallyValid => Errors.Count == 0;
        public int PoseCount => Poses.Count;
        public int SampleCount => Samples.Count;

        public static PoseDataset Load(string path)
        {
            var data = new PoseDataset { Path = path };
            if (!File.Exists(path))
            {
                data.Errors.Add("Missing pose evidence file: " + path);
                return data;
            }

            string[] lines;
            try { lines = File.ReadAllLines(path); }
            catch (Exception exception)
            {
                data.Errors.Add("Unreadable pose evidence file: " + exception.Message);
                return data;
            }

            if (lines.Length < 2)
            {
                data.Errors.Add("Pose evidence file has no data rows: " + path);
                return data;
            }

            if (lines[0].Trim() != string.Join(",", Columns))
                data.Errors.Add($"Unexpected header '{lines[0]}' in {System.IO.Path.GetFileName(path)}.");

            for (int index = 1; index < lines.Length; index++)
            {
                string line = lines[index];
                if (string.IsNullOrWhiteSpace(line))
                {
                    data.Errors.Add($"Blank row at line {index + 1}.");
                    continue;
                }

                string[] fields = line.Split(',');
                if (fields.Length != Columns.Length)
                {
                    data.Errors.Add($"Row {index + 1} has {fields.Length} fields, expected {Columns.Length}.");
                    continue;
                }

                var sample = new PoseSample { Pose = fields[0].Trim() };
                if (string.IsNullOrEmpty(sample.Pose))
                {
                    data.Errors.Add($"Row {index + 1} has an empty pose name.");
                    continue;
                }

                if (!TryInt(fields[1], out sample.Frame) ||
                    !TryDouble(fields[2], out sample.TimeSeconds) ||
                    !TryDouble(fields[3], out sample.LeftDegrees) ||
                    !TryDouble(fields[4], out sample.RightDegrees) ||
                    !TryDouble(fields[5], out sample.LeftWeight) ||
                    !TryDouble(fields[6], out sample.RightWeight) ||
                    !TryDouble(fields[7], out sample.HipAreaMin) ||
                    !TryInt(fields[8], out sample.HipBelow35Pct) ||
                    !TryInt(fields[9], out sample.HipAbove200Pct) ||
                    !TryDouble(fields[10], out sample.MaxHipVertexStepMeters))
                {
                    data.Errors.Add($"Row {index + 1} has a value that is not a finite number.");
                    continue;
                }

                data.Samples.Add(sample);
            }

            data.Validate();
            return data;
        }

        void Validate()
        {
            if (Samples.Count == 0)
            {
                Errors.Add("No numeric rows could be parsed.");
                return;
            }

            foreach (string pose in Samples.Select(sample => sample.Pose).Distinct())
                Poses.Add(pose);

            if (Poses.Count != ExpectedPoseCount)
                Errors.Add($"Sampled {Poses.Count} poses, expected {ExpectedPoseCount}.");

            foreach (string pose in Poses)
            {
                List<PoseSample> rows = Samples.Where(sample => sample.Pose == pose).ToList();
                List<int> frames = rows.Select(row => row.Frame).ToList();
                if (frames.Count != frames.Distinct().Count())
                    Errors.Add($"Pose '{pose}' repeats a frame index.");
                if (rows.Count != ExpectedFrameCount)
                    Errors.Add($"Pose '{pose}' has {rows.Count} frames, expected {ExpectedFrameCount}.");
                if (frames.Count > 0 && (frames.Min() != 0 || frames.Max() != ExpectedFrameCount - 1))
                    Errors.Add($"Pose '{pose}' does not cover frames 0..{ExpectedFrameCount - 1}.");
            }

            foreach (PoseSample sample in Samples)
            {
                string where = $"{sample.Pose}[{sample.Frame}]";
                if (!IsFinite(sample.HipAreaMin) || sample.HipAreaMin <= 0)
                    Errors.Add($"{where}: hip_area_min must be a positive finite number.");
                if (!IsFinite(sample.MaxHipVertexStepMeters) || sample.MaxHipVertexStepMeters < 0)
                    Errors.Add($"{where}: max_hip_vertex_step_m must be a non-negative finite number.");
                if (sample.LeftWeight < 0 || sample.RightWeight < 0)
                    Errors.Add($"{where}: contour blend weights must be non-negative.");
                if (sample.HipBelow35Pct < 0 || sample.HipAbove200Pct < 0)
                    Errors.Add($"{where}: triangle counts must be non-negative integers.");

                // Definitional cross-check of the recorder's 0.35 threshold: a frame whose
                // minimum ratio is at or above 0.35 cannot contain a triangle below 0.35.
                if (sample.HipAreaMin >= CompressionThreshold && sample.HipBelow35Pct != 0)
                    Errors.Add($"{where}: hip_area_min {sample.HipAreaMin:F5} is >= {CompressionThreshold} but " +
                               $"hip_below_35pct is {sample.HipBelow35Pct}.");

                // The recorder only writes a step once a previous frame exists.
                if (sample.Frame == 0 && sample.MaxHipVertexStepMeters != 0)
                    Errors.Add($"{where}: frame 0 must have a zero vertex step.");
            }
        }

        public bool HasPose(string pose) => Poses.Contains(pose);

        public IEnumerable<PoseSample> ForPose(string pose) =>
            Samples.Where(sample => sample.Pose == pose);

        /// <summary>Worst (lowest) triangle-area ratio reached by the pose.</summary>
        public double MinArea(string pose) => ForPose(pose).Min(sample => sample.HipAreaMin);

        /// <summary>Total number of compressed hip triangles across the pose's frames.</summary>
        public int CompressedSum(string pose) => ForPose(pose).Sum(sample => sample.HipBelow35Pct);

        /// <summary>
        /// Mean per-frame hip vertex step, excluding the structural frame-0 zero so the
        /// comparison measures motion rather than the recorder's first-row convention.
        /// </summary>
        public double MeanStep(string pose)
        {
            List<PoseSample> moving = ForPose(pose).Where(sample => sample.Frame > 0).ToList();
            return moving.Count == 0 ? 0 : moving.Average(sample => sample.MaxHipVertexStepMeters);
        }

        public string Describe() =>
            $"{System.IO.Path.GetFileName(Path)}: {SampleCount} rows, {PoseCount} poses, {Errors.Count} errors";

        static bool TryDouble(string text, out double value) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        static bool TryInt(string text, out int value) =>
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

        static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>
    /// Evidence-completeness audit. The required items mirror what the accepted
    /// 33A.5E, 33A.5E.1 and 33A.6 milestones actually shipped
    /// (<c>MILESTONE_*_FINAL_REPORT.md</c>, <c>_MANUAL_TEST_GUIDE.md</c>, <c>_FILES.txt</c>
    /// and rendered fixtures), not a new anatomical standard.
    /// </summary>
    internal static class AnatomicalEvidenceAudit
    {
        public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        public static string DocsDirectory => Path.Combine(ProjectRoot, "docs");

        public static string EvidenceDirectory(string milestone) =>
            Path.Combine(DocsDirectory, "Evidence", "Milestone" + milestone);

        public static PoseDataset LoadPoseSamples(string milestone, string label) =>
            PoseDataset.Load(Path.Combine(EvidenceDirectory(milestone), label + "-pose-samples.csv"));

        /// <summary>
        /// Checks a submission's supporting evidence. <paramref name="candidate"/> means the
        /// label is being proposed for production, which requires the full deliverable set;
        /// otherwise only the two inputs needed to compute a comparison are required.
        /// </summary>
        public static EvidenceAuditResult Audit(string milestone, string label, bool candidate)
        {
            string directory = EvidenceDirectory(milestone);
            var result = new EvidenceAuditResult(milestone, label, candidate);

            RequireFile(result, directory, label + "-import.txt", "import summary");
            RequireFile(result, directory, label + "-pose-samples.csv", "pose samples");
            if (!candidate) return result;

            RequireFile(result, directory, label + "-14-athlete-frames.csv", "14-athlete live capture");
            if (!HasRender(directory, label))
                result.Missing.Add($"rendered {label} views (*.png / *.jpg)");
            RequireFile(result, DocsDirectory, "MILESTONE_" + milestone + "_FINAL_REPORT.md", "final report");
            RequireFile(result, DocsDirectory, "MILESTONE_" + milestone + "_MANUAL_TEST_GUIDE.md", "manual test guide");
            RequireFile(result, DocsDirectory, "MILESTONE_" + milestone + "_FILES.txt", "files manifest");
            return result;
        }

        static void RequireFile(EvidenceAuditResult result, string directory, string name, string description)
        {
            string path = Path.Combine(directory, name);
            if (!File.Exists(path)) result.Missing.Add($"{description} ({name})");
        }

        static bool HasRender(string directory, string label)
        {
            if (!Directory.Exists(directory)) return false;
            string[] patterns = { label + "-*.png", label + "-*.jpg", label + "-*.jpeg" };
            return patterns.Any(pattern => Directory.GetFiles(directory, pattern).Length > 0);
        }
    }

    internal sealed class EvidenceAuditResult
    {
        public readonly string Milestone;
        public readonly string Label;
        public readonly bool Candidate;
        public readonly List<string> Missing = new List<string>();

        public EvidenceAuditResult(string milestone, string label, bool candidate)
        {
            Milestone = milestone;
            Label = label;
            Candidate = candidate;
        }

        public bool Complete => Missing.Count == 0;

        public string Describe() =>
            Complete
                ? $"{Milestone} '{Label}' {(Candidate ? "candidate" : "baseline")} evidence is complete."
                : $"{Milestone} '{Label}' {(Candidate ? "candidate" : "baseline")} evidence is incomplete: " +
                  string.Join("; ", Missing);
    }
}
