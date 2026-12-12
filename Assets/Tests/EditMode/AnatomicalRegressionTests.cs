using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ToduStudios.WaterPolo.Tests
{
    /// <summary>
    /// Guard rails that keep an unsuccessful anatomical candidate out of production.
    ///
    /// Two different kinds of evidence are checked and must not be conflated:
    /// <list type="bullet">
    /// <item><b>Live asset measurements</b> read the current production prefab, mesh and
    /// Avatar directly through the Asset Database.</item>
    /// <item><b>Historical CSV checks</b> process the recorded 33A.7A pose captures. They
    /// prove what the recorder observed and that the comparison gate rejects the known
    /// regressive candidate; they do not measure the current scene.</item>
    /// </list>
    ///
    /// No test here claims that a numeric pass proves visual anatomical realism. The gate
    /// only establishes "not worse than the recorded production baseline".
    /// </summary>
    [TestFixture]
    public sealed class AnatomicalRegressionTests
    {
        const string Milestone = "33A7A";

        const string ProductionPrefab =
            "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab";

        const string BodyRendererName = "AthleteBody";
        const string CorrectivesScriptName = "AthletePoseCorrectives.cs";

        static readonly Regex ImportCounts = new Regex(
            @"^Body (?<vertices>\d+) vertices, (?<triangles>\d+) triangles, (?<bones>\d+) mapped skin bones, " +
            @"(?<shapes>\d+) shapes, (?<bytes>\d+) bytes\. Avatar (?<avatar>.+?) valid (?<valid>True|False) " +
            @"human (?<human>True|False)\.",
            RegexOptions.CultureInvariant);

        static PoseDataset before;
        static PoseDataset after;

        [OneTimeSetUp]
        public void LoadHistoricalEvidence()
        {
            before = AnatomicalEvidenceAudit.LoadPoseSamples(Milestone, "Before");
            after = AnatomicalEvidenceAudit.LoadPoseSamples(Milestone, "After");
        }

        // ---------------------------------------------------------------------------------
        // 1. Live production asset: prefab, mesh, skeleton count, blend shapes and Avatar.
        // ---------------------------------------------------------------------------------
        [Test]
        [Category("LiveAsset")]
        public void LiveProductionAthlete_MatchesRecordedBaselineAndKeepsValidHumanoidAvatar()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionPrefab);
            Assert.That(prefab, Is.Not.Null, "Production athlete prefab is missing at " + ProductionPrefab);

            var body = FindBody(prefab);
            Assert.That(body, Is.Not.Null, $"Production prefab has no '{BodyRendererName}' SkinnedMeshRenderer.");
            Mesh mesh = body.sharedMesh;
            Assert.That(mesh, Is.Not.Null, "Production AthleteBody has no shared mesh.");

            string importPath = Path.Combine(AnatomicalEvidenceAudit.EvidenceDirectory(Milestone), "Before-import.txt");
            Assert.That(File.Exists(importPath), Is.True, "The recorded baseline import summary is missing.");
            Match recorded = ImportCounts.Match(File.ReadAllText(importPath).Trim());
            Assert.That(recorded.Success, Is.True, "The baseline import summary has an unexpected format.");

            int triangles = (int)(mesh.GetIndexCount(0) / 3);
            Assert.That(mesh.vertexCount, Is.EqualTo(int.Parse(recorded.Groups["vertices"].Value)),
                "Production vertex count differs from the recorded baseline. An unvalidated candidate " +
                "may have been integrated; re-run the 33A.7A capture before changing the baseline.");
            Assert.That(triangles, Is.EqualTo(int.Parse(recorded.Groups["triangles"].Value)),
                "Production triangle count differs from the recorded baseline.");
            Assert.That(body.bones.Length, Is.EqualTo(int.Parse(recorded.Groups["bones"].Value)),
                "Skin bone count differs from the recorded baseline.");
            Assert.That(mesh.blendShapeCount, Is.EqualTo(int.Parse(recorded.Groups["shapes"].Value)),
                "Blend-shape count differs from the recorded baseline.");
            Assert.That(recorded.Groups["valid"].Value, Is.EqualTo("True"));
            Assert.That(recorded.Groups["human"].Value, Is.EqualTo("True"));

            Animator animator = prefab.GetComponentInChildren<Animator>(true);
            Assert.That(animator, Is.Not.Null, "Production athlete prefab has no Animator.");
            Assert.That(animator.avatar, Is.Not.Null, "Production athlete Animator has no Avatar.");
            Assert.That(animator.avatar.isValid, Is.True, "Production Avatar is invalid.");
            Assert.That(animator.avatar.isHuman, Is.True, "Production Avatar is not Humanoid.");

            // The 33A.7A fit added a Muscle_* shape family. Its presence means the rejected
            // candidate reached the production FBX without passing this gate.
            List<string> muscleShapes = Enumerable.Range(0, mesh.blendShapeCount)
                .Select(mesh.GetBlendShapeName)
                .Where(name => name.StartsWith("Muscle_", StringComparison.Ordinal))
                .ToList();
            Assert.That(muscleShapes, Is.Empty,
                "Production mesh contains the 33A.7A candidate-only Muscle_* blend shapes: " + string.Join(", ", muscleShapes));

            AssertCorrectiveWiring(prefab, mesh);
        }

        // ---------------------------------------------------------------------------------
        // 2. Historical CSV structure and metric-definition consistency.
        // ---------------------------------------------------------------------------------
        [Test]
        [Category("HistoricalEvidence")]
        public void HistoricalPoseEvidence_IsCompleteAndInternallyConsistent()
        {
            foreach (PoseDataset dataset in new[] { before, after })
            {
                Assert.That(dataset.Errors, Is.Empty,
                    $"Structural problems in {dataset.Describe()}:\n  - " + string.Join("\n  - ", dataset.Errors));
                Assert.That(dataset.SampleCount, Is.EqualTo(PoseDataset.ExpectedPoseCount * PoseDataset.ExpectedFrameCount),
                    $"{dataset.Describe()} should sample every pose at every frame.");
                Assert.That(dataset.PoseCount, Is.EqualTo(PoseDataset.ExpectedPoseCount));

                foreach (string pose in dataset.Poses)
                {
                    var frames = dataset.ForPose(pose).Select(sample => sample.Frame).OrderBy(frame => frame).ToList();
                    Assert.That(frames, Is.EqualTo(Enumerable.Range(0, PoseDataset.ExpectedFrameCount).ToList()),
                        $"Pose '{pose}' in {dataset.Describe()} does not contain frames 0..{PoseDataset.ExpectedFrameCount - 1}.");
                }
            }

            Assert.That(after.Poses, Is.EquivalentTo(before.Poses),
                "The candidate dataset was captured over a different pose set and cannot be compared.");

            // The recorder's threshold is applied to the same frame: a frame whose minimum
            // ratio is at or above 0.35 must report zero compressed triangles. This validates
            // that hip_area_min and hip_below_35pct describe the same measurement.
            foreach (PoseDataset dataset in new[] { before, after })
            {
                foreach (PoseSample sample in dataset.Samples.Where(sample => sample.HipAreaMin >= PoseDataset.CompressionThreshold))
                {
                    Assert.That(sample.HipBelow35Pct, Is.Zero,
                        $"{dataset.Describe()} {sample.Pose}[{sample.Frame}]: hip_area_min {sample.HipAreaMin:F5} " +
                        $"but hip_below_35pct is {sample.HipBelow35Pct}.");
                }
            }
        }

        // ---------------------------------------------------------------------------------
        // 3. Hip minimum triangle-area ratio.
        // ---------------------------------------------------------------------------------
        [Test]
        [Category("HistoricalEvidence")]
        public void HipAreaGate_AcceptsTheBaseline_AndRejectsThe33A7ACandidate()
        {
            RegressionReport self = AnatomicalGate.Compare(before, before);
            Assert.That(self.Accepted, Is.True, "The gate must not reject the baseline against itself.\n" + self.Describe());

            RegressionReport report = AnatomicalGate.Compare(before, after);
            Assert.That(report.Coverage, Is.Empty, report.Describe());
            Assert.That(report.PosesCompared, Is.EqualTo(before.PoseCount), report.Describe());
            Assert.That(report.Area, Is.Not.Empty,
                "The gate failed to detect the known 33A.7A hip-area regression.\n" + report.Describe());
            Assert.That(report.Area.Count, Is.EqualTo(before.PoseCount),
                "Every pose regressed in 33A.7A; the gate should flag all of them.\n" + report.Describe());
            Assert.That(report.Area.Any(finding => finding.Contains("'Sitting'")), Is.True,
                "The seated pose is the worst documented case and must be flagged.\n" + report.Describe());
            Assert.That(report.Accepted, Is.False, "The 33A.7A candidate must be rejected.\n" + report.Describe());
        }

        // ---------------------------------------------------------------------------------
        // 4. Excessive hip triangle compression (count of triangles below the 0.35 ratio).
        // ---------------------------------------------------------------------------------
        [Test]
        [Category("HistoricalEvidence")]
        public void HipCompressionGate_AcceptsTheBaseline_AndRejectsThe33A7ACandidate()
        {
            RegressionReport self = AnatomicalGate.Compare(before, before);
            Assert.That(self.Compression, Is.Empty, "The gate must not reject the baseline against itself.\n" + self.Describe());

            RegressionReport report = AnatomicalGate.Compare(before, after);
            Assert.That(report.Compression, Is.Not.Empty,
                "The gate failed to detect the known 33A.7A compression increase.\n" + report.Describe());
            Assert.That(report.Compression.Count, Is.GreaterThanOrEqualTo(11),
                "33A.7A increased hip_below_35pct in at least eleven poses.\n" + report.Describe());

            int baselineTotal = before.Poses.Sum(before.CompressedSum);
            int candidateTotal = after.Poses.Sum(after.CompressedSum);
            Assert.That(candidateTotal, Is.GreaterThan(baselineTotal),
                $"Total compressed hip triangles should increase for 33A.7A ({baselineTotal} -> {candidateTotal}).");
        }

        // ---------------------------------------------------------------------------------
        // 5. Frame-to-frame hip vertex displacement.
        // ---------------------------------------------------------------------------------
        [Test]
        [Category("HistoricalEvidence")]
        public void HipDisplacementGate_AcceptsTheBaseline_AndDetectsCandidateMotionIncrease()
        {
            RegressionReport self = AnatomicalGate.Compare(before, before);
            Assert.That(self.Displacement, Is.Empty, "The gate must not reject the baseline against itself.\n" + self.Describe());

            RegressionReport report = AnatomicalGate.Compare(before, after);
            Assert.That(report.Displacement.Count, Is.GreaterThanOrEqualTo(5),
                "33A.7A moved hip vertices further between frames in several poses.\n" + report.Describe());
            Assert.That(report.Displacement.Any(finding => finding.Contains("'Walking'")), Is.True,
                "Walking had the largest recorded step increase and must be flagged.\n" + report.Describe());
            Assert.That(report.Displacement.All(finding => finding.Contains("max_hip_vertex_step_m")), Is.True,
                "Every displacement finding must cite the step metric.\n" + report.Describe());
        }

        // ---------------------------------------------------------------------------------
        // 6. A candidate is rejected when its supporting evidence is incomplete.
        // ---------------------------------------------------------------------------------
        [Test]
        [Category("EvidenceAudit")]
        public void CandidateEvidenceAudit_RejectsTheIncomplete33A7ASubmission()
        {
            EvidenceAuditResult baseline = AnatomicalEvidenceAudit.Audit(Milestone, "Before", candidate: false);
            Assert.That(baseline.Complete, Is.True,
                "The recorded baseline must supply the inputs needed for a comparison.\n" + baseline.Describe());

            EvidenceAuditResult dataOnly = AnatomicalEvidenceAudit.Audit(Milestone, "After", candidate: false);
            Assert.That(dataOnly.Complete, Is.True,
                "The 33A.7A capture did write import and pose summaries.\n" + dataOnly.Describe());

            EvidenceAuditResult candidate = AnatomicalEvidenceAudit.Audit(Milestone, "After", candidate: true);
            Assert.That(candidate.Complete, Is.False,
                "33A.7A shipped without the deliverables required before integration.\n" + candidate.Describe());

            string[] expected = { "14-athlete", "rendered", "final report", "manual test guide", "files manifest" };
            foreach (string item in expected)
                Assert.That(candidate.Missing.Any(missing => missing.IndexOf(item, StringComparison.OrdinalIgnoreCase) >= 0),
                    Is.True, $"The audit should report the missing {item}.\n" + candidate.Describe());
        }

        // ---------------------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------------------
        static SkinnedMeshRenderer FindBody(GameObject prefab) =>
            prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(renderer => renderer.name == BodyRendererName);

        static void AssertCorrectiveWiring(GameObject prefab, Mesh mesh)
        {
            Component correctives = prefab.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(component => component != null && ScriptName(component).EndsWith(CorrectivesScriptName, StringComparison.Ordinal));
            Assert.That(correctives, Is.Not.Null, "Production prefab is missing the " + CorrectivesScriptName + " component.");

            var serialized = new SerializedObject(correctives);
            SerializedProperty fit = serialized.FindProperty("fit");
            Assert.That(fit, Is.Not.Null, "AthletePoseCorrectives.fit is not serialized on the production prefab.");
            SerializedProperty groups = fit.FindPropertyRelative("groups");
            Assert.That(groups, Is.Not.Null, "AthletePoseCorrectives.fit.groups is not serialized.");
            Assert.That(groups.arraySize, Is.GreaterThan(0), "AthletePoseCorrectives has no corrective groups.");

            var shapes = new HashSet<string>(Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName));
            var unknown = new List<string>();
            int channels = 0;
            for (int group = 0; group < groups.arraySize; group++)
            {
                SerializedProperty list = groups.GetArrayElementAtIndex(group).FindPropertyRelative("channels");
                if (list == null) continue;
                for (int channel = 0; channel < list.arraySize; channel++)
                {
                    SerializedProperty shape = list.GetArrayElementAtIndex(channel).FindPropertyRelative("shape");
                    if (shape == null || string.IsNullOrEmpty(shape.stringValue)) continue;
                    channels++;
                    if (!shapes.Contains(shape.stringValue)) unknown.Add(shape.stringValue);
                }
            }

            Assert.That(channels, Is.GreaterThan(0), "AthletePoseCorrectives has no shape channels.");
            Assert.That(unknown, Is.Empty,
                "AthletePoseCorrectives references blend shapes that the production mesh does not contain: " +
                string.Join(", ", unknown.Distinct()));
        }

        static string ScriptName(Component component)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty script = serialized.FindProperty("m_Script");
            return script?.objectReferenceValue == null ? string.Empty : AssetDatabase.GetAssetPath(script.objectReferenceValue);
        }
    }
}
