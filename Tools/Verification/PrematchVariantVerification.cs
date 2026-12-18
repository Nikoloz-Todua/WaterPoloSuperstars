using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Milestone 33A.7C.2 fixture. Runs the real production Quick Match sequence with each
/// cinematic direction forced, records telemetry and frames, then exercises skip and
/// rotation-memory behavior. Run from the Boot lobby in Play Mode.
/// </summary>
public static class PrematchVariantVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7C2/";
    const string FramesRoot = "Temp/C2Films/";
    const int Seed = 4871;

    public static Task<string> V01() => RunVariants(new[] { 0 }, false);
    public static Task<string> V02() => RunVariants(new[] { 1 }, false);
    public static Task<string> V03() => RunVariants(new[] { 2 }, false);
    public static Task<string> V04() => RunVariants(new[] { 3 }, false);
    public static Task<string> AllVariants() => RunVariants(new[] { 0, 1, 2, 3 }, false);
    public static Task<string> AllVariantsWithClips() => RunVariants(new[] { 0, 1, 2, 3 }, true);
    public static Task<string> Skips() => RunSkips();

    static async Task<string> RunVariants(int[] variants, bool clip)
    {
        await Until(() => HubApplication.Instance != null && Find<HubView>() != null, "Boot lobby ready", 25);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var oldVariant = PrematchVariantOverride.RequestedVariant;
        int oldSeed = PrematchVariantOverride.RequestedSeed;
        var lines = new List<string>();
        Directory.CreateDirectory(Evidence);
        app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
        try
        {
            foreach (int id in variants)
            {
                string key = PrematchVariantCatalog.Get(id).key;
                string dir = FramesRoot + key + "/";
                Time.captureDeltaTime = clip ? .05f : .06f;
                Directory.CreateDirectory(dir);
                PrematchVariantOverride.Force(id);
                PrematchVariantOverride.SetSeed(Seed);
                await StartQuickMatch();
                var intro = Find<PreMatchPresentation>();
                var seats = Find<PoolsideReserveBenches>();
                var match = Find<PrototypeMatch>();
                var roster = Find<PrototypeRoster>();
                float start = match.PresentationTime - intro.StageElapsed;
                Require(intro.CastCount == 14 && roster.Members.Count == 14, "Fourteen starter presentation slots");
                Require(seats.Count == 0, "Overview starts with empty reserve benches");
                Require(intro.CurrentVariantId == key, "The selected variant drives the presentation");
                lines.Add($"{key}: forced variant {id}, seed {intro.PresentationSeed}, sequence {intro.CurrentSequence}.");
                lines.AddRange(await Observe(intro, seats, match, key, id, dir, clip));
                File.WriteAllLines(FramesRoot+key+".txt",lines);
                Time.captureDeltaTime=0;
                Require(!intro.Active, "Prematch released");
                await Until(() => seats.Count == 16, "Both reserve benches filled", 15);
                RequireSeats(seats);
                Require(GameObject.Find("Prematch practice balls") == null, "Practice balls cleared");
                Require(Object.FindObjectsByType<BallController>().Length == 1, "One official ball");
                await Until(() => match.IsPeriodSprint, "Opening sprint starts", 15);
                float sprintAt = match.PresentationTime - start;
                float end = Time.unscaledTime + 24f;
                while ((!match.IsPlaying || match.AwaitingOpeningPossession || Time.timeScale < .99f) &&
                       Time.unscaledTime < end)
                    await Awaitable.NextFrameAsync();
                Require(match.IsPlaying && !match.AwaitingOpeningPossession && Time.timeScale >= .99f,
                    "Opening race reaches live possession and restores ordinary time");
                lines.Add($"{key}: sprint at {sprintAt:F2}s, live play at {match.PresentationTime - start:F2}s, " +
                    $"scale {Time.timeScale:F2}, seats {seats.Count}.");
                app.ReturnToLobby(true);
                await Until(() => !app.Busy && Find<HubView>() != null, "Exit to lobby", 25);
            }
            File.WriteAllLines(Evidence + (variants.Length==1?"Trial"+variants[0]:"Verified-variants")+".txt", lines);
            return string.Join(Environment.NewLine, lines);
        }
        finally
        {
            Time.captureDeltaTime=0;
            PrematchVariantOverride.Force(oldVariant);
            PrematchVariantOverride.SetSeed(oldSeed);
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "Isolated match closed", 20);
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "Original lobby restored", 20);
            Require(Hashes() == hashes, "Profile and backup hash equality");
            lines.Add("Profile and backup hashes matched.");
            File.WriteAllLines(Evidence + (variants.Length==1?"Trial"+variants[0]:"Verified-variants")+".txt", lines);
        }
    }

    static async Task<List<string>> Observe(PreMatchPresentation intro, PoolsideReserveBenches seats,
        PrototypeMatch match, string key, int variantId, string dir, bool clip)
    {
        var lines = new List<string>();
        var expected = new List<PreMatchStage>
        {
            PreMatchStage.ArenaIntro, PreMatchStage.TeamWalkout, PreMatchStage.FormalLineup, PreMatchStage.TeamApplause,
            PreMatchStage.CaptainExchange, PreMatchStage.CaptainGreetings, PreMatchStage.PoolEntry,
            PreMatchStage.Warmup, PreMatchStage.WaterHuddle, PreMatchStage.HumanFormation,
            PreMatchStage.OpponentFormation, PreMatchStage.MatchStartTransition
        };
        bool waterHuddles = new SerializedObject(intro).FindProperty("inWaterHuddles").boolValue;
        if (!waterHuddles) expected.Remove(PreMatchStage.WaterHuddle);
        if (!intro.PresentationVariant.HasWarmup) expected.Remove(PreMatchStage.Warmup);
        int contacts=0, transfers=0, greetings=0, entries=0;
        bool collected=false;
        double begin=EditorApplication.timeSinceStartup;
        float clock=match.Clock.Remaining;
        var counts=new List<int>();
        int lastCount=-1;
        int nextStage = 0;
        var seenShots = new List<string>();
        var stageShots = new Dictionary<PreMatchStage, List<string>>();
        var stageStarted = new Dictionary<PreMatchStage, float>();
        var stageSeconds = new Dictionary<PreMatchStage, float>();
        PreMatchStage stage = PreMatchStage.Complete;
        float last = 0f, nextCapture = 0f, presentationStart = match.PresentationTime - intro.StageElapsed;
        int frame = 0, warmPasses = 0, warmCatches = 0, warmShots = 0, warmSaves = 0, warmFakes = 0;
        float interval = clip ? 1f/12f : .16f;
        while (intro.Active)
        {
            float now = match.PresentationTime;
            if (intro.Stage != stage)
            {
                if (stage != PreMatchStage.Complete)
                {
                    stageSeconds[stage] = now - last;
                    lines.Add($"  {stage,-22} {now - presentationStart,6:F2}s  {string.Join(", ", stageShots[stage])}");
                }
                last = now;
                stage = intro.Stage;
                stageStarted[stage] = now;
                stageShots[stage] = new List<string>();
                Require(nextStage < expected.Count && stage == expected[nextStage],
                    $"Stage order: expected {expected[Math.Min(nextStage, expected.Count - 1)]}, saw {stage}");
                nextStage++;
            }
            if (intro.Stage != PreMatchStage.ArenaIntro && intro.StageElapsed > .4f) RequireSeats(seats);
            if (intro.Stage == PreMatchStage.Warmup)
            {
                Require(intro.WarmupAthletes == 14, "Starter-only practice");
                Require(intro.PoolEntryContacts == 14 && intro.ReserveEntryContacts == 0, "Starter-only water entry");
                warmPasses = Mathf.Max(warmPasses, intro.WarmupPasses);
                warmCatches = Mathf.Max(warmCatches, intro.WarmupCatches);
                warmShots = Mathf.Max(warmShots, intro.WarmupShots);
                warmSaves = Mathf.Max(warmSaves, intro.WarmupSaves);
                warmFakes = Mathf.Max(warmFakes, intro.WarmupFakes);
            }
            Require(match.Clock.Remaining==clock,"Clock stopped");
            contacts=Math.Max(contacts,intro.MovingGreetings);
            greetings=Math.Max(greetings,intro.Greetings-intro.MovingGreetings);
            transfers=Math.Max(transfers,intro.PennantTransfers);
            entries=Math.Max(entries,intro.PoolEntryContacts);
            collected |= intro.OfficialCollected;
            if(stage is PreMatchStage.HumanFormation or PreMatchStage.OpponentFormation && intro.VisibleCards!=lastCount)
            {
                counts.Add(intro.VisibleCards);
                lastCount=intro.VisibleCards;
            }
            string shot = intro.CurrentShot;
            if (!string.IsNullOrEmpty(shot) && !stageShots[intro.Stage].Contains(shot))
            {
                stageShots[intro.Stage].Add(shot);
                seenShots.Add(shot);
                if (intro.CurrentShotId != null && intro.Stage != PreMatchStage.Warmup)
                    Require(intro.CurrentShotId.StartsWith("v" + (variantId + 1) + "."),
                        $"Variant shot id belongs to {key}: {intro.CurrentShotId}");
                lines.Add($"  shot {intro.CurrentShotId ?? "-"}  {shot}");
            }
            if (now - presentationStart >= nextCapture)
            {
                nextCapture += interval;
                ScreenCapture.CaptureScreenshot($"{dir}frame-{frame++:0000}.png");
            }
            await Awaitable.NextFrameAsync();
        }
        stageSeconds[stage] = match.PresentationTime - last;
        lines.Add($"  {stage,-22} {match.PresentationTime - presentationStart,6:F2}s  {string.Join(", ", stageShots[stage])}");
        if (nextStage != expected.Count)
            throw new InvalidOperationException($"Presentation ended after {nextStage} of {expected.Count} stages.");
        Require(seenShots.Count > 0, "Variant shots were evaluated");
        Require(!intro.PresentationVariant.HasWarmup || warmPasses > 0 && warmCatches > 0 && warmShots > 0, "At least one pass, catch and shot");
        Require(!intro.PresentationVariant.HasWarmup || warmFakes > 0, "At least one progressive fake");
        lines.Add($"  official collected {collected}, pennants {transfers}, captain greeting {greetings}, moving contacts {contacts}, entries {entries}, cards {string.Join(",",counts)}");
        lines.Add($"  warm-up: passes {warmPasses}, catches {warmCatches}, shots {warmShots}, saves {warmSaves}, fakes {warmFakes}.");
        lines.Add($"  duration {match.PresentationTime - presentationStart:F2}s; frames {frame}; wall {EditorApplication.timeSinceStartup-begin:F2}s.");
        Require(transfers==2 && greetings==1 && contacts==49 && entries==14,"Paired interaction and water contacts");
        Require(counts.Where(x=>x>0).SequenceEqual(new[]{1,2,4,6,7,1,2,4,6,7}),"Both card sequences");
        Require(collected==intro.PresentationVariant.OfficialLeads,"Ceremonial ownership");
        Require((match.PresentationTime - presentationStart) < 95f, "Professional duration below 95 seconds");
        return lines;
    }

    public static async Task<string> Crossover()
    {
        var app=HubApplication.Instance;
        var original=app.Progression;
        string hashes=Hashes();
        int? old=PrematchVariantOverride.RequestedVariant;
        int seed=PrematchVariantOverride.RequestedSeed;
        try
        {
            PrematchVariantOverride.Force(0);
            PrematchVariantOverride.SetSeed(Seed);
            app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
            await StartQuickMatch();
            var intro=Find<PreMatchPresentation>();
            object Read(object o,string field) => o.GetType().GetField(field,System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).GetValue(o);
            var teams=(Array)Read(Read(intro,"cast"),"teams");
            var actors=teams.Cast<Array>().SelectMany(x=>x.Cast<object>()).ToArray();
            var roots=actors.Select(a=>(Transform)Read(a,"Root")).ToArray();
            var previous=roots.Select(r=>r.position).ToArray();
            var clap=new bool[14];
            float separation=100, walkSpacing=100, retreat=0;
            int frames=0, contacts=0;
            bool swapped=false;
            var lines=new List<string>();
            double until=EditorApplication.timeSinceStartup+70;
            while(intro.Active && intro.Stage!=PreMatchStage.PoolEntry)
            {
                Require(EditorApplication.timeSinceStartup<until,"Crossover timed out");
                bool crossing=intro.Stage==PreMatchStage.CaptainGreetings;
                for(int i=0;i<14;i++)
                {
                    var position=roots[i].position;
                    if(intro.Stage==PreMatchStage.TeamApplause)
                    {
                        Vector3 Palm(string field)
                        {
                            var p=actors[i].GetType().GetProperty(field).GetValue(actors[i]);
                            return (Vector3)p.GetType().GetProperty("Position").GetValue(p);
                        }
                        if(Vector3.Distance(Palm("LeftPalm"),Palm("RightPalm"))<.025f) clap[i]=true;
                    }
                    if(crossing && i%7==6)
                        retreat=Mathf.Max(retreat,(previous[i].x-position.x)*(i<7?1:-1));
                    previous[i]=position;
                    for(int j=i+1;j<14;j++)
                    {
                        float gap=Vector3.ProjectOnPlane(position-roots[j].position,Vector3.up).magnitude;
                        if(crossing || intro.Stage==PreMatchStage.CaptainExchange) separation=Mathf.Min(separation,gap);
                        if(intro.Stage==PreMatchStage.TeamWalkout) walkSpacing=Mathf.Min(walkSpacing,gap);
                    }
                }
                if(crossing)
                {
                    frames++;
                    swapped=roots.Take(7).Min(t=>t.position.x)>roots.Skip(7).Max(t=>t.position.x);
                    contacts=intro.MovingGreetings;
                }
                await Awaitable.NextFrameAsync();
            }
            lines.Add($"Clap contacts under 25 mm {clap.Count(x=>x)}/14, captain contacts {clap[6]} and {clap[13]}.");
            lines.Add($"Both teams swapped sides {swapped}, {frames} moving samples, {contacts} greetings, max backward captain step {retreat*1000:F2} mm.");
            lines.Add($"Minimum horizontal root separation during walk {walkSpacing:F3} m, exchange and crossover {separation:F3} m.");
            File.WriteAllLines(Evidence+"Crossover.txt",lines);
            Require(walkSpacing>.55f && separation>.60f && clap.All(x=>x) && swapped && contacts==49 && retreat<.005f,"Captain sequence and crossover");
            return string.Join(Environment.NewLine,lines);
        }
        finally
        {
            PrematchVariantOverride.Force(old);
            PrematchVariantOverride.SetSeed(seed);
            if(SceneManager.GetActiveScene().name=="OlympicMatchArena") app.ReturnToLobby(true);
            await Until(()=>!app.Busy,"Exit");
            app.UseVerificationProfile(original);
            app.OpenLobby();
            await Until(()=>Find<HubView>()?.Service==original,"Restore lobby");
            Require(hashes==Hashes(),"Profile hashes");
        }
    }

    static async Task<string> RunSkips()
    {
        await Until(() => HubApplication.Instance != null && Find<HubView>() != null, "Boot lobby ready", 25);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var oldVariant = PrematchVariantOverride.RequestedVariant;
        int oldSeed = PrematchVariantOverride.RequestedSeed;
        var lines = new List<string>();
        Directory.CreateDirectory(Evidence);
        PrematchVariantOverride.Force(3);
        PrematchVariantOverride.SetSeed(Seed);
        app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
        try
        {
            var stages = new[]
            {
                PreMatchStage.ArenaIntro, PreMatchStage.ArenaIntro, PreMatchStage.TeamWalkout, PreMatchStage.FormalLineup,
                PreMatchStage.TeamApplause, PreMatchStage.CaptainExchange, PreMatchStage.CaptainGreetings,
                PreMatchStage.PoolEntry, PreMatchStage.Warmup, PreMatchStage.HumanFormation, PreMatchStage.OpponentFormation
            };
            int test=0;
            foreach (var skip in stages)
            {
                int id=test<2?3:(test-2)%4;
                if(skip==PreMatchStage.Warmup) id=2;
                PrematchVariantOverride.Force(id);
                Time.captureDeltaTime=.20f;
                await StartQuickMatch();
                var intro = Find<PreMatchPresentation>();
                var seats = Find<PoolsideReserveBenches>();
                var match = Find<PrototypeMatch>();
                Require(intro.CastCount == 14, "Fourteen starters staged");
                float clock=match.Clock.Remaining;
                Require(intro.Captain(PrototypeTeam.Blue)!=null && intro.Captain(PrototypeTeam.White)!=null &&
                    !intro.Goalkeeper(PrototypeTeam.Blue).IsFieldPlayer && !intro.Goalkeeper(PrototypeTeam.White).IsFieldPlayer,"Captains and keepers");
                if (test++==0) await SkipWithKeyboard(intro);
                else
                {
                    await Until(() =>
                    {
                        if(!intro.Active) return true;
                        if(intro.Stage==skip) return intro.StageElapsed>(skip==PreMatchStage.ArenaIntro?5.7f:.55f);
                        // Use the supported Next action to reach the requested cut. Allow
                        // physical entries to complete when the target is the drill.
                        if(intro.Stage!=PreMatchStage.PoolEntry) intro.Advance();
                        return false;
                    },skip+" reached",70);
                    Require(intro.Active && intro.Stage == skip, "Skip stage reached");
                    intro.SkipAll();
                }
                Time.captureDeltaTime=0;
                Require(!intro.Active, "Prematch released");
                await Until(() => seats.Count == 16, "Reserves seated after skip", 15);
                RequireSeats(seats);
                Require(GameObject.Find("Prematch practice balls") == null, "Practice balls cleared");
                Require(Object.FindObjectsByType<BallController>().Length == 1, "One official ball");
                await Until(() => match.IsPeriodSprint, "Opening sprint after skip", 15);
                Require(Find<PrototypeRoster>().Members.Distinct().Count()==14 && match.Clock.Remaining==clock &&
                    Camera.allCamerasCount==1 && Time.timeScale==1 && Find<PlayerSelection>()!=null &&
                    GameObject.Find("Ceremonial competition ball")==null,"Clean sprint setup");
                lines.Add($"v{id+1} skip {skip}: seats {seats.Count}, sprint reached, scale {Time.timeScale:F2}.");
                app.ReturnToLobby(true);
                await Until(() => !app.Busy && Find<HubView>() != null, "Exit to lobby", 25);
            }
            return string.Join(Environment.NewLine, lines);
        }
        finally
        {
            Time.captureDeltaTime=0;
            PrematchVariantOverride.Force(oldVariant);
            PrematchVariantOverride.SetSeed(oldSeed);
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "Isolated match closed", 20);
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "Original lobby restored", 20);
            Require(Hashes() == hashes, "Profile and backup hash equality");
            lines.Add("Profile and backup hashes matched.");
            File.WriteAllLines(Evidence + "Verified-skips.txt", lines);
        }
    }

    /// <summary>Editor-only rotation checks. No match is started.</summary>
    public static string Selection()
    {
        var oldVariant = PrematchVariantOverride.RequestedVariant;
        int oldSeed = PrematchVariantOverride.RequestedSeed;
        string savedHistory = PlayerPrefs.GetString(PrematchVariantSelection.StorageKey, "");
        var lines = new List<string>();
        try
        {
            Time.captureDeltaTime=0;
            PrematchVariantOverride.Force(null);
            PrematchVariantOverride.SetSeed(-1);
            PrematchVariantSelection.ResetHistory();
            int[] ids = Enumerable.Range(0, 12).Select(_ => (int)PrematchVariantSelection.BeginNewMatch().VariantId).ToArray();
            lines.Add("Rotation: " + string.Join(",", ids));
            for (int i = 1; i < ids.Length; i++)
                Require(ids[i] != ids[i - 1], "No immediate repetition, including across cycle boundaries");
            for (int cycle = 0; cycle < ids.Length; cycle += 4)
                Require(ids.Skip(cycle).Take(4).Distinct().Count() == 4, "Every cycle contains all four variants");
            Require(ids.Distinct().Count() == 4, "All four variants are reachable");

            var active = PrematchVariantSelection.Pending;
            string persisted=PlayerPrefs.GetString(PrematchVariantSelection.StorageKey);
            Require(ReferenceEquals(active,PrematchVariantSelection.ForPresentation()),"Same plan on scene reload");
            PrematchVariantSelection.ClearPending();
            var next=PrematchVariantSelection.ForPresentation();
            Require(persisted==PlayerPrefs.GetString(PrematchVariantSelection.StorageKey),"Direct launch leaves history intact");
            var resumed=PrematchVariantSelection.BeginNewMatch();
            Require(next.VariantId==resumed.VariantId && next.Seed==resumed.Seed,"Persisted state after static reset");
            lines.Add("Scene reuse and persisted choice after clearing the pending plan passed.");
            for(int i=0;i<128;i++)
            {
                int[] bag=PrematchVariantSelection.BuildCycle(new[]{i%4},i);
                Require(bag[0]!=i%4 && bag.Distinct().Count()==4,"Independent boundary shuffle");
            }
            PlayerPrefs.SetString(PrematchVariantSelection.StorageKey,"{\"version\":1,\"cycle\":\"2,1,3,0\",\"index\":1,\"last\":2}");
            Require((int)PrematchVariantSelection.BeginNewMatch(true).VariantId==3,"Unused deciding-round pick");
            lines.Add("128 bag boundaries and unused premium promotion passed.");
            PlayerPrefs.SetString(PrematchVariantSelection.StorageKey, "garbage");
            var fromInvalid = PrematchVariantSelection.BeginNewMatch();
            Require(PrematchVariantCatalog.Contains((int)fromInvalid.VariantId), "Invalid history recovers");
            lines.Add("Invalid history recovered to " + fromInvalid.DisplayName + ".");

            PlayerPrefs.SetString(PrematchVariantSelection.StorageKey, "");
            var first = PrematchVariantSelection.BeginNewMatch();
            lines.Add("First match selects " + first.DisplayName + ".");

            int[] before = PrematchVariantSelection.Recent();
            PrematchVariantOverride.Force(2);
            PrematchVariantOverride.SetSeed(Seed);
            var previewA = PrematchVariantSelection.BeginNewMatch();
            var previewB = PrematchVariantSelection.BeginNewMatch();
            int[] after = PrematchVariantSelection.Recent();
            Require(previewA.VariantId == PrematchVariantId.AthleticPreparation, "Forced variant honored");
            Require(previewA.Seed == Seed && previewB.Seed == Seed, "Forced seed reproduces");
            Require(before.SequenceEqual(after), "Forced previews leave rotation history untouched");
            lines.Add("Forced previews honor variant and seed without consuming history.");
            return string.Join(Environment.NewLine, lines);
        }
        finally
        {
            PrematchVariantOverride.Force(oldVariant);
            PrematchVariantOverride.SetSeed(oldSeed);
            if (string.IsNullOrEmpty(savedHistory)) PlayerPrefs.DeleteKey(PrematchVariantSelection.StorageKey);
            else PlayerPrefs.SetString(PrematchVariantSelection.StorageKey, savedHistory);
            PlayerPrefs.Save();
            PrematchVariantSelection.ClearPending();
        }
    }

    static async Task StartQuickMatch()
    {
        await Until(() => Find<HubView>() != null, "Lobby");
        Find<HubView>().home.play.onClick.Invoke();
        await Until(() => FindButton("Mode_quick") != null, "Quick Match button");
        FindButton("Mode_quick").onClick.Invoke();
        await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Production arena", 30);
        await Until(() => Find<PreMatchPresentation>()?.Active == true, "Prematch begins", 20);
    }

    static async Task SkipWithKeyboard(PreMatchPresentation intro)
    {
        var previous = InputSystem.settings.backgroundBehavior;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            // The Editor may be unfocused while the Pipeline drives Play Mode. Keep the
            // injected key alive so the production skip action still receives it.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Backspace));

            await Until(() => !intro.Active, "Backspace skips the establishing shot");
        }
        finally
        {
            InputSystem.settings.backgroundBehavior = previous;
            InputSystem.RemoveDevice(keyboard);
        }
    }

    static void RequireSeats(PoolsideReserveBenches seats)
    {
        foreach (var team in new[] { PrototypeTeam.Blue, PrototypeTeam.White })
        {
            var members = seats.Members.Where(x => x.Team == team).ToArray();
            Require(members.Length == 8 && members.Count(x => x.Goalkeeper) == 1 &&
                members.Select(x => x.MatchAthleteId).Distinct().Count() == 8,
                "Eight unique reserve identities and one reserve keeper per team");
        }
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static Button FindButton(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    static async Task Until(Func<bool> condition, string label, float seconds = 10)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (!condition())
        {
            Require(EditorApplication.timeSinceStartup < end, label);
            await Awaitable.NextFrameAsync();
        }
    }

    static string Hashes() => string.Join(" ", new[] { HubApplication.SavePath, HubApplication.SavePath + ".bak" }
        .Select(path => File.Exists(path) ? Convert.ToBase64String(SHA256.Create().ComputeHash(File.ReadAllBytes(path))) : "absent"));

    sealed class MemoryProfile : IProfileRepository
    {
        string content;
        public LocalProfile Load() => content == null ? null : LocalProfileCodec.FromJson(content);
        public void Save(LocalProfile profile) => content = JsonUtility.ToJson(profile);
    }
}
