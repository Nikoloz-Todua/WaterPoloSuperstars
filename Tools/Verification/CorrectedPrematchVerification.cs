using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CorrectedPrematchVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7C11/";
    const string Frames = "Temp/CorrectedPrematchVerification/";

    public static Task<string> Full() => Run(new[] { PreMatchStage.Complete });
    public static Task<string> Skips() => Run(new[] { PreMatchStage.ArenaIntro, PreMatchStage.TeamWalkout,
        PreMatchStage.CaptainExchange, PreMatchStage.TeamApplause, PreMatchStage.HumanFormation, PreMatchStage.OpponentFormation });

    static async Task<string> Run(PreMatchStage[] skipAt)
    {
        await Until(() => HubApplication.Instance != null && Find<HubView>() != null, "Boot lobby ready", 20);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var log = new List<string>();
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Frames);
        var isolated=new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions);
        app.UseVerificationProfile(isolated);
        try
        {
            await Until(() => !app.Busy, "Boot scene activation finished", 20);
            app.OpenLobby();
            foreach (var skip in skipAt)
            {
                await Until(() => !app.Busy && Find<HubView>()?.Service==isolated, "Isolated lobby", 20);
                Find<HubView>().home.play.onClick.Invoke();
                await Until(() => FindButton("Mode_quick") != null, "Quick Match button");
                FindButton("Mode_quick").onClick.Invoke();
                await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Production arena", 25);
                await Until(() => Find<PreMatchPresentation>()?.Active == true, "Prematch begins");
                var intro = Find<PreMatchPresentation>();
                var seats = Find<PoolsideReserveBenches>();
                var match = Find<PrototypeMatch>();
                var roster = Find<PrototypeRoster>();
                float start = match.PresentationTime - intro.StageElapsed;
                Require(intro.CastCount == 14 && roster.Members.Count == 14, "Fourteen starter presentation slots");
                Require(seats.Count == 0, "Empty overview seats");
                if (skip == PreMatchStage.Complete) await Observe(intro, seats, match, log);
                else
                {
                    await Until(() => intro.Stage == skip, skip.ToString(), 65);
                    if (skip == PreMatchStage.ArenaIntro) await SkipWithKeyboard(intro);
                    else if (skip==PreMatchStage.TeamApplause) FindButton("SkipIntro").onClick.Invoke();
                    else intro.SkipAll();
                }
                Require(!intro.Active, "Prematch released");
                await Until(() => seats.Count == 16, "Both reserve benches filled after handoff");
                RequireSeats(seats);
                Require(FindNamed("Prematch practice balls") == null, "Practice balls cleared");
                Require(Object.FindObjectsByType<BallController>().Length == 1, "One official ball");
                await Until(() => match.IsPeriodSprint, "Opening sprint starts", 12);
                log.Add($"{skip}: presentation elapsed {match.PresentationTime-start:F2}s through opening staging; " +
                    $"seats={seats.Count}; cameras={Camera.allCamerasCount}; scale={Time.timeScale:F3}.");
                if (skip == PreMatchStage.Complete)
                {
                    float next=0f;
                    float end=Time.unscaledTime+19f;
                    float minimumScale=Time.timeScale;
                    int frame=Directory.GetFiles(Frames,"*.png").Length;
                    do
                    {
                        minimumScale=Mathf.Min(minimumScale,Time.timeScale);
                        if(Time.unscaledTime>=next)
                        {
                            next=Time.unscaledTime+.1f;
                            ScreenCapture.CaptureScreenshot(Frames+$"{frame++:0000}.png");
                        }
                        await Awaitable.NextFrameAsync();
                    } while ((!match.IsPlaying || match.AwaitingOpeningPossession || Time.timeScale<.99f) && Time.unscaledTime<end);
                    Require(match.IsPlaying && !match.AwaitingOpeningPossession && Time.timeScale>=.99f,
                        "Opening race reaches live possession and restores ordinary time");
                    log.Add($"Natural start reached live play. Minimum scale {minimumScale:F3}, restored scale {Time.timeScale:F3}.");
                }
                app.ReturnToLobby(true);
                await Until(() => !app.Busy && Find<HubView>() != null, "Exit to lobby", 20);
            }
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "Isolated match closed", 20);
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "Original lobby restored", 20);
            Require(Hashes() == hashes, "Profile and backup hash equality");
            log.Add("Profile and backup hashes matched.");
            File.WriteAllLines(Evidence + (skipAt.Length == 1 ? "Canonical-telemetry.txt" : "Skip-telemetry.txt"),log);
        }
    }

    static async Task Observe(PreMatchPresentation intro,PoolsideReserveBenches seats,PrototypeMatch match,List<string> log)
    {
        var stage = PreMatchStage.Complete;
        var frameTimes = new List<float>();
        var shots = new HashSet<string>();
        var cards = new HashSet<PreMatchStage>();
        var applauseParticipants=new HashSet<object>();
        bool applause=false;
        int measured=0, backwards=0, transfers=0, greetings=0;
        var captainPositions=new Dictionary<object,Vector3>();
        var cast=Read(intro,"cast");
        var teams=(Array)Read(cast,"teams");
        var interactions=Read(cast,"interactions");
        float start=match.PresentationTime-intro.StageElapsed;
        float next=0f;
        int frame=0, passes=0, catches=0, shotsTaken=0;
        while (intro.Active)
        {
            if (intro.Stage != stage)
            {
                if (frameTimes.Count > 0)
                {
                    frameTimes.Sort();
                    log.Add($"{stage} sampled Windows frame interval median {frameTimes[frameTimes.Count/2]:F2} ms.");
                    frameTimes.Clear();
                }
                stage=intro.Stage;
                log.Add($"{match.PresentationTime-start:F2}s {stage}; cast={intro.CastCount}; seats={seats.Count}; frame={frame}.");
            }
            if (intro.Stage != PreMatchStage.ArenaIntro && intro.StageElapsed > .4f) RequireSeats(seats);
            if (intro.Stage == PreMatchStage.Warmup)
            {
                Require(intro.WarmupAthletes == 14 && intro.PracticeBallCount == 4, "Starter-only practice");
                Require(intro.PoolEntryContacts == 14 && intro.ReserveEntryContacts == 0, "Starter-only water entry");
                passes=intro.WarmupPasses;
                catches=intro.WarmupCatches;
                shotsTaken=intro.WarmupShots;
            }
            if (stage == PreMatchStage.CaptainExchange)
            {
                foreach (var captain in (Array)Read(interactions,"captains"))
                {
                    var rig=(Transform)Read(captain,"Root");
                    if(captainPositions.TryGetValue(captain,out var previous))
                    {
                        var movement=Vector3.ProjectOnPlane(rig.position-previous,Vector3.up);
                        if (intro.StageElapsed>6.65f && movement.magnitude>.003f)
                        {
                            measured++;
                            if(Vector3.Dot(movement.normalized,rig.forward)<-.05f) backwards++;
                        }
                    }
                    captainPositions[captain]=rig.position;
                }
                transfers=Mathf.Max(transfers,intro.PennantTransfers);
                greetings=Mathf.Max(greetings,intro.Greetings);
            }
            if (stage == PreMatchStage.TeamApplause)
            {
                if(!applause)
                {
                    foreach(var captain in (Array)Read(interactions,"captains"))
                    {
                        var rig=(Transform)Read(captain,"Root");
                        Require(Vector3.ProjectOnPlane(rig.position-(Vector3)Read(captain,"Mark"),Vector3.up).magnitude<.015f,
                            "Captain settles on his team mark");
                    }
                }
                applause=true;
                foreach(var team in teams)
                foreach(var athlete in (Array)team)
                {
                    var left=Property(athlete,"LeftPalm");
                    var right=Property(athlete,"RightPalm");
                    if(Vector3.Distance((Vector3)Property(left,"Position"),(Vector3)Property(right,"Position"))<.020f &&
                        Vector3.Dot((Vector3)Property(left,"Normal"),(Vector3)Property(right,"Normal"))<-.55f)
                        applauseParticipants.Add(athlete);
                }
            }
            if (stage is PreMatchStage.HumanFormation or PreMatchStage.OpponentFormation &&
                intro.StageElapsed>.85f && cards.Add(stage))
                log.Add(CheckCards(intro,stage));
            var shot=intro.CurrentShot;
            if (!string.IsNullOrEmpty(shot) && shots.Add(shot)) log.Add($"{match.PresentationTime-start:F2}s shot {shot}");
            if(match.PresentationTime >= next)
            {
                next=match.PresentationTime+.10f;
                ScreenCapture.CaptureScreenshot(Frames+$"{frame++:0000}.png");
            }
            else frameTimes.Add(Time.unscaledDeltaTime*1000f);
            await Awaitable.NextFrameAsync();
        }
        log.Add($"Natural presentation {match.PresentationTime-start:F2}s. Passes {passes}, catches {catches}, shots {shotsTaken}. Frames {frame}.");
        log.Add($"Captain transfers {transfers}, greetings {greetings}, return samples {measured}, backward samples {backwards}. " +
            $"Applause actors with opposed palms within 20 mm: {applauseParticipants.Count}.");
        Require(cards.Count==2 && applause,"Both seven-card sequences and applause");
        Require(transfers==2 && measured>8 && backwards==0,"Both flags transfer and captains walk forward to their marks");
        Require(applauseParticipants.Count>=8,"Several independent applause contacts");
        Require(passes > 0 && catches > 0 && shotsTaken > 0, "At least one pass, catch and shot");
    }

    const BindingFlags Members=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Read(object target,string name) => target.GetType().GetField(name,Members).GetValue(target);
    static object Property(object target,string name) => target.GetType().GetProperty(name,Members).GetValue(target);

    static string CheckCards(PreMatchPresentation intro,PreMatchStage stage)
    {
        var home=Find<PlayerSelection>().HumanTeam;
        var side=stage==PreMatchStage.HumanFormation ? home : home==PrototypeTeam.Blue?PrototypeTeam.White:PrototypeTeam.Blue;
        var actual=Find<PrototypeRoster>().Members.Where(x=>x.Team==side).ToArray();
        var formation=Read(intro,"formation");
        var cards=(Array)Read(formation,"cards");
        var seen=new HashSet<SwimmerIdentity>();
        var details=new List<string>();
        var starterCard=typeof(MatchRules).GetMethod("StartingAthleteCard",Members);
        int keepers=0, captains=0;
        foreach(var card in cards)
        {
            var identity=(SwimmerIdentity)Read(card,"Identity");
            var name=((TMPro.TMP_Text)Read(card,"Name")).text;
            var role=((TMPro.TMP_Text)Read(card,"Role")).text;
            var number=((TMPro.TMP_Text)Read(card,"Number")).text;
            var rating=((TMPro.TMP_Text)Read(card,"Rating")).text;
            var worldCanvas=(Canvas)Read(card,"Canvas");
            var plate=(Graphic)Read(card,"Plate");
            Require(actual.Contains(identity) && seen.Add(identity),"Unique actual first-team athlete");
            var (definition,level)=((AthleteDefinition,int))starterCard.Invoke(Find<MatchRules>(),new object[]{identity});
            if(definition!=null) Require(name==definition.name && rating==definition.Overall(level).ToString(),
                "Formation identity and actual rating match roster definition");
            else Require(rating.Length==0,"Absent rating stays blank");
            Require(number==identity.CapNumber.ToString("00"),"Cap number matches");
            Require(worldCanvas.renderMode==RenderMode.WorldSpace && worldCanvas.worldCamera!=null &&
                plate.GetComponent<CanvasRenderer>()!=null && ((CanvasGroup)Read(card,"Group")).alpha>.99f,
                "Fully visible world-space formation card with renderer");
            if(role.StartsWith("GK")) keepers++;
            if(role.Contains("  C")) captains++;
            details.Add($"#{number} {name} ({role}, {rating})");
        }
        Require(seen.Count==7 && keepers==1 && captains==1,"Seven cards, one captain and one goalkeeper");
        return $"{side} world-space formation: "+string.Join("; ",details);
    }

    static async Task SkipWithKeyboard(PreMatchPresentation intro)
    {
        var keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Backspace));
            await Until(() => !intro.Active,"Backspace skips the establishing shot");
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }
    static void RequireSeats(PoolsideReserveBenches seats)
    {
        foreach (var team in new[] { PrototypeTeam.Blue, PrototypeTeam.White })
        {
            var members=seats.Members.Where(x => x.Team == team).ToArray();
            Require(members.Length == 8 && members.Count(x => x.Goalkeeper) == 1 &&
                members.Select(x => x.MatchAthleteId).Distinct().Count() == 8, "Eight unique reserve identities and one reserve keeper per team");
        }
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static GameObject FindNamed(string name) => GameObject.Find(name);
    static Button FindButton(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);
    static void Require(bool condition,string message) { if (!condition) throw new InvalidOperationException(message); }

    static async Task Until(Func<bool> condition,string label,float seconds=10)
    {
        double end=EditorApplication.timeSinceStartup+seconds;
        while (!condition())
        {
            Require(EditorApplication.timeSinceStartup < end,label);
            await Awaitable.NextFrameAsync();
        }
    }

    static string Hashes() => string.Join(" ",new[] { HubApplication.SavePath, HubApplication.SavePath+".bak" }
        .Select(path => File.Exists(path) ? Convert.ToBase64String(SHA256.Create().ComputeHash(File.ReadAllBytes(path))) : "absent"));

    sealed class MemoryProfile : IProfileRepository
    {
        string content;
        public LocalProfile Load() => content == null ? null : LocalProfileCodec.FromJson(content);
        public void Save(LocalProfile profile) => content=JsonUtility.ToJson(profile);
    }
}

