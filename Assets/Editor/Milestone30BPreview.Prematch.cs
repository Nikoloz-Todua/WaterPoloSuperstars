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
        const string CoachesLab = Lab + "Coaches/";
        const string PrematchLab = Lab + "Prematch Presentation/";
        const string PrematchCase = "WaterPolo.30K3A.Fixture";
        const string PrematchSeed = "WaterPolo.30K3A.CastingSeed";
        const string InteractionsLab = Lab + "Ceremonial Interactions/";
        const string AquaticLab = Lab + "Aquatic Transitions/";
        const string WarmupLab = Lab + "Professional Warmup/";
        const string FormationLab = Lab + "Team Huddles and Formation/";

        [MenuItem(WarmupLab+"Multi-Ball Warmup Overview")]
        static void MultiBallWarmup()=>LaunchPrematch("PoolEntry");
        [MenuItem(WarmupLab+"Passing Shooting and Goalkeeper Practice")]
        static void PracticeDrills()=>LaunchPrematch("PoolEntry");
        [MenuItem(FormationLab+"In-Water Team Gathering and Aquatic Cheer")]
        static void AquaticGather()=>LaunchPrematch("Huddles");
        [MenuItem(FormationLab+"Human Starting-Seven Formation")]
        static void HumanCards()=>LaunchPrematch("HumanCards");
        [MenuItem(FormationLab+"Opponent Starting-Seven Formation")]
        static void OpponentCards()=>LaunchPrematch("OpponentCards");
        [MenuItem(FormationLab+"Complete Professional Prematch")]
        static void CompleteProfessionalPrematch()=>LaunchPrematch("Full");

        [MenuItem(InteractionsLab+"Full Team Moving Greetings")]
        static void FullTeamGreetings()=>LaunchPrematch("Exchange");
        [MenuItem(AquaticLab+"Facility-Side Entry and Warm-Up")]
        static void FacilityEntry()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Competition Field Long-Side Entry")]
        static void CompetitionEntry()=>LaunchPrematch("PoolEntry");

        [MenuItem(InteractionsLab+"Simultaneous Team Walkout")]
        static void SimultaneousWalkout()=>LaunchPrematch("Walkout");
        [MenuItem(InteractionsLab+"Human and Opponent Camera Focus")]
        static void BothFocus()=>LaunchPrematch("Walkout");
        [MenuItem(InteractionsLab+"Captain Approach")]
        static void CaptainApproach()=>LaunchPrematch("Exchange");
        [MenuItem(InteractionsLab+"Physical Pennant Exchange")]
        static void PhysicalPennants()=>LaunchPrematch("Exchange");
        [MenuItem(InteractionsLab+"Captain Greeting (High-Five)")]
        static void CaptainHandshake()=>LaunchPrematch("Exchange");
        [MenuItem(InteractionsLab+"Standing High-Five")]
        static void StandingFive()=>LaunchPrematch("Exchange");
        [MenuItem(InteractionsLab+"Walking High-Five")]
        static void WalkingFive()=>LaunchPrematch("Exchange");
        [MenuItem(InteractionsLab+"Complete Captain Crossover and Greetings")]
        static void Crossover()=>LaunchPrematch("Exchange");
        [MenuItem(InteractionsLab+"Ceremony Interaction Skip")]
        static void SkipContact()=>LaunchPrematch("Exchange");

        [MenuItem(AquaticLab+"Pool Edge Preparation")]
        static void EdgePrep()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Deck-to-Water Entry")]
        static void WaterEntry()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Water Entry Splash")]
        static void EntrySplash()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Underwater Entry Momentum")]
        static void EntryMomentum()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Natural Resurfacing")]
        static void EntrySurface()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Entry-to-Freestyle Transition")]
        static void EntryCrawl()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Multiple Athlete Pool Entry")]
        static void EntryGroup()=>LaunchPrematch("PoolEntry");
        [MenuItem(AquaticLab+"Explosive Vertical Thrust")]
        static void WaterThrust()=>LaunchPrematch("Thrust");
        [MenuItem(AquaticLab+"Vertical Thrust Recovery")]
        static void ThrustRecovery()=>LaunchPrematch("Thrust");
        [MenuItem(AquaticLab+"Aquatic Transition Skip")]
        static void EntrySkip()=>LaunchPrematch("PoolEntry");

        [MenuItem(CoachesLab + "Coach Model and Materials")]
        static void CoachModel() => LaunchPrematch("CoachOrbit");
        [MenuItem(CoachesLab + "Coach Natural Standing")]
        static void CoachStand() => LaunchPrematch("CoachOrbit");
        [MenuItem(CoachesLab + "Coach Professional Walking")]
        static void CoachWalk() => LaunchPrematch("CoachWalk");
        [MenuItem(CoachesLab + "Coach Observation and Instructions")]
        static void CoachObserve() => LaunchPrematch("CoachCue");
        [MenuItem(CoachesLab + "Team Coach Appearance Comparison")]
        static void CoachKits() => LaunchPrematch("Kits");
        [MenuItem(CoachesLab + "Both Coaches Poolside")]
        static void CoachesAtPool() => LaunchPrematch("Kits");

        [MenuItem(PrematchLab + "Professional Stadium Introduction")]
        static void TestStadium() => LaunchPrematch("Full");
        [MenuItem(PrematchLab + "Entrance Tunnel Inspection")]
        static void TestThreshold() => LaunchPrematch("Threshold");
        [MenuItem(PrematchLab + "Cinematic Athlete Walkout")]
        static void TestWalkout() => LaunchPrematch("Walkout");
        [MenuItem(PrematchLab + "Human Team Featured Entrance")]
        static void TestFeatured() => LaunchPrematch("Walkout");
        [MenuItem(PrematchLab + "Natural Formal Lineup")]
        static void TestLineup() => LaunchPrematch("Lineup");
        [MenuItem(PrematchLab + "Individual Starting Athlete Showcase")]
        static void TestIndividualAthletes() => LaunchPrematch("Lineup");
        [MenuItem(PrematchLab + "Independent Team Progression")]
        static void TestIndependentProgress() => LaunchPrematch("Exchange");
        [MenuItem(PrematchLab + "Animated Team Matchup Graphic")]
        static void TestGraphic() => LaunchPrematch("Matchup");
        [MenuItem(PrematchLab + "Dynamic Cinematic Casting")]
        static void TestCasting() => LaunchPrematch("Casting", 1);
        [MenuItem(PrematchLab + "Full Current Prematch Presentation")]
        static void TestFullCeremony() => LaunchPrematch("Full");
        [MenuItem(PrematchLab + "Skip and Gameplay Handoff")]
        static void TestSkipCeremony() => LaunchPrematch("Full");

        static void LaunchPrematch(string fixture, int seed = 0)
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
