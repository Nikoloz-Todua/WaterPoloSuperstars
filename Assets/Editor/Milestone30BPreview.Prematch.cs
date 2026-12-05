using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class Milestone30BPreview
    {
        const string PrematchCase = "WaterPolo.30K3A.Fixture";
        const string PrematchSeed = "WaterPolo.30K3A.CastingSeed";

        public static void LaunchPrematch(string fixture, int seed = 0)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            SessionState.SetString(PrematchCase, fixture);
            SessionState.SetInt(PrematchSeed, seed);
            Launch(Scenario.Match);
        }

        static void ClearPrematchFixture()
        {
            SessionState.EraseString(PrematchCase);
            SessionState.EraseInt(PrematchSeed);
        }

        static async Task StagePrematchFixture()
        {
            string fixture = SessionState.GetString(PrematchCase, "");
            if (fixture == "" || fixture == "Full") return;
            await WaitFor(() => Object.FindAnyObjectByType<PreMatchPresentation>()?.Active == true, 8f);
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            var staff = Object.FindAnyObjectByType<PoolsideCoaches>();
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();

            if (fixture.StartsWith("ReserveBench", StringComparison.Ordinal))
            {
                intro.SkipAll();
                await StageReserveBench(fixture, match);
                return;
            }

            if (fixture == "CoachOrbit" || fixture == "Kits")
            {
                intro.SkipAll();
                var observer = Object.FindAnyObjectByType<ArenaDeveloperCamera>();
                int first = observer.viewpoints.Length;
                foreach (PrototypeTeam side in new[] { PrototypeTeam.Blue, PrototypeTeam.White })
                {
                    var coach = staff.Actor(side);
                    if (coach == null) continue;
                    Vector3[] angles = fixture == "Kits" ? new[] { new Vector3(.42f,1.35f,3.6f) } :
                        new[] { new Vector3(.42f,1.35f,3.6f), new Vector3(3.4f,1.25f,.46f), new Vector3(.45f,1.3f,-3.7f) };
                    foreach (var angle in angles)
                    {
                        var eye = new GameObject("Test Lab coach camera").transform;
                        eye.position = coach.TransformPoint(angle);
                        eye.LookAt(coach.position + Vector3.up * .96f);
                        observer.viewpoints = observer.viewpoints.Append(eye).ToArray();
                    }
                }
                observer.SetView(first);
                match.GameplayView.GetComponent<Camera>().fieldOfView = 35f;
                return;
            }

            var enter = typeof(PreMatchPresentation).GetMethod("Enter", BindingFlags.NonPublic | BindingFlags.Instance);
            var shotField = typeof(PreMatchPresentation).GetField("shotList", BindingFlags.NonPublic | BindingFlags.Instance);
            if (fixture == "CoachWalk")
            {
                var list = Object.Instantiate((PrematchShotList)shotField.GetValue(intro));
                list.shots = list.shots.Where(s => s.stage != PreMatchStage.TeamWalkout).Append(
                    new PrematchShot("Coach walking",PreMatchStage.TeamWalkout,0f,PrematchSubject.HumanCoach,
                        new Vector3(-1.12f,1.44f,3.45f),new Vector3(-1.0f,1.44f,3.35f),
                        new Vector3(.13f,1.04f,0f),new Vector3(.1f,1.04f,0f),39f)).ToArray();
                shotField.SetValue(intro,list);
            }
            PreMatchStage stage = fixture switch
            {
                "Threshold" or "Matchup" => PreMatchStage.ArenaIntro,
                "Lineup" => PreMatchStage.FormalLineup,
                "CoachCue" => PreMatchStage.PresentationHold,
                "Exchange" => PreMatchStage.CaptainExchange,
                "PoolEntry" => PreMatchStage.PoolEntry,
                "HumanCards" => PreMatchStage.HumanFormation,
                "OpponentCards" => PreMatchStage.OpponentFormation,
                "Huddles" => PreMatchStage.WaterHuddle,
                "Thrust" => PreMatchStage.VerticalThrust,
                _ => PreMatchStage.TeamWalkout
            };
            if(fixture=="Huddles")
            {
                var cast=typeof(PreMatchPresentation).GetField("cast",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(intro);
                var aquatic=cast.GetType().GetProperty("Aquatic").GetValue(cast);
                aquatic.GetType().GetMethod("SampleEntry").Invoke(aquatic,new object[]{12f,match.PresentationTime,0f});
            }
            enter.Invoke(intro,new object[] { stage });
            if (fixture == "Threshold" || fixture == "Matchup")
            {
                var elapsed = typeof(PreMatchPresentation).GetField("stageStarted",BindingFlags.NonPublic | BindingFlags.Instance);
                elapsed.SetValue(intro,match.PresentationTime - (fixture == "Threshold" ? 4.9f : 2.5f));
            }
        }
    }
}
