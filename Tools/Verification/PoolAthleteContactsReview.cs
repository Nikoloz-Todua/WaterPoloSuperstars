using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Object=UnityEngine.Object;

// Run from Boot Play Mode in MainLobby. Exercises every available appearance
// in the saved Practice Pool using the real Studio selector and motor APIs.
public static class PoolAthleteContactsReview
{
    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load() => json == null ? null : LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile p) => json = JsonUtility.ToJson(p);
    }
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static Button Button(string name) => Object.FindObjectsByType<Button>().Single(b => b.name == name);
    static async Task Until(Func<bool> test)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        while (!test() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
        if (!test()) throw new InvalidOperationException("Practice/Studio route timed out");
    }
    static async Task Wait(float seconds)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
    }
    static int FootContacts(WaterInteractionEffects water)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var contacts = typeof(WaterInteractionEffects).GetField("contacts",flags).GetValue(water);
        var totals = (int[])contacts.GetType().GetField("totals",flags).GetValue(contacts);
        var kind = contacts.GetType().Assembly.GetType("ToduStudios.WaterPolo.WaterContactKind");
        return totals[Convert.ToInt32(Enum.Parse(kind,"Kick"))];
    }

    public static async Task<string> Run()
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        var result = new List<string> { "appearance,height,left_entries,right_entries,kicks,tread,normal_speed,sprint_speed,returned" };
        string folder = "docs/Evidence/Milestone33B13/";
        Directory.CreateDirectory("Temp/B13/Appearances");
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
            Find<HubView>().home.team.onClick.Invoke();
            Button("OpenAthleteStudio").onClick.Invoke();
            await Until(() => Find<AthleteStudioStage>() != null && !app.Busy);
            var seen = new HashSet<string>();
            var stage = Find<AthleteStudioStage>();
            string initial = stage.AppearanceId;
            Button("NextPreparedAthlete").onClick.Invoke();
            Button("PreviousPreparedAthlete").onClick.Invoke();
            if (Find<AthleteStudioStage>().AppearanceId != initial) throw new Exception("Previous/Next selector mismatch");
            int count = 1 + AthleteLibrary.Current.entries.Skip(1).Count(e=>e.ready);
            for (int i=0;i<count;i++)
            {
                stage=Find<AthleteStudioStage>();
                string id=stage.AppearanceId;
                if(!seen.Add(id)) throw new Exception("Repeated appearance: "+id);
                float height=AthleteLibrary.Current.entries[stage.AppearanceIndex].height;
                Button("OpenPracticePool").onClick.Invoke();
                await Until(()=>Find<PracticePoolController>() != null && Find<PlayerSelection>()?.ActivePlayer!=null && !app.Busy);
                var p=Find<PlayerSelection>().ActivePlayer;
                var visual=p.GetComponentInChildren<RiggedSwimmerVisual>();
                if(visual.AppearanceId!=id) throw new Exception("Practice appearance mismatch "+id);
                var fx=Find<WaterInteractionEffects>();
                fx.Quality=WaterEffectsQuality.High;
                var input=p.GetComponent<SwimmerInput>();
                input.enabled=false;
                var stamina=p.GetComponent<SwimmerStamina>();
                await Wait(.55f);
                p.Motor.SetMoveInput(Vector2.up);
                await Wait(1.8f);
                float normal=p.Motor.Velocity.magnitude;
                if(i==0||i==4||i==count-1) ScreenCapture.CaptureScreenshot("Temp/B13/Appearances/"+id+"-normal.png");
                Button("ResetAthlete").onClick.Invoke();
                stamina.RequestSprint(true);
                p.Motor.SetMoveInput(Vector2.up);
                await Wait(1.35f);
                float sprint=p.Motor.Velocity.magnitude;
                if(i==0||i==4||i==count-1) ScreenCapture.CaptureScreenshot("Temp/B13/Appearances/"+id+"-sprint.png");
                p.Motor.SetMoveInput(Vector2.zero);
                stamina.RequestSprint(false);
                await Wait(.30f);
                int left=fx.LeftHandEntries,right=fx.RightHandEntries,kicks=FootContacts(fx),tread=fx.TreadEmissions;
                Button("ExitPractice").onClick.Invoke();
                await Until(()=>Find<HubView>()?.Page=="Athlete Studio"&&!app.Busy);
                bool returned=Find<AthleteStudioStage>().AppearanceId==id;
                result.Add(FormattableString.Invariant($"{id},{height},{left},{right},{kicks},{tread},{normal:F2},{sprint:F2},{returned}"));
                if(!returned)throw new Exception("Studio lost selected appearance "+id);
                Button("NextPreparedAthlete").onClick.Invoke();
            }
            Find<HubView>().Show("Lobby");
            return string.Join("\n",result);
        }
        finally
        {
            File.WriteAllLines(folder+"Appearance-contacts.csv",result);
            if(Find<PracticePoolController>()!=null) Button("ExitPractice").onClick.Invoke();
            app.UseVerificationProfile(original);
        }
    }
}
