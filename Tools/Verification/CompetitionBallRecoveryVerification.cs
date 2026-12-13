using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Profile-isolated production trials. Start Editor Play from Boot before invoking an entry.</summary>
public static class CompetitionBallRecoveryVerification
{
    const string Evidence = "Temp/Wps33A7B21/";
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

    public static Task<string> Acquisition() => InQuickMatch("Acquisition",async (match,ball)=>
    {
        var roster=Find<PrototypeRoster>();
        var player=Find<PlayerSelection>().ActivePlayer;
        if(player==null || !player.IsFieldPlayer) player=roster.FieldPlayers.First(p=>p.Team==Find<PlayerSelection>().HumanTeam);
        Find<PlayerSelection>().Select(player);
        foreach(var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled=false;
        foreach(var input in Object.FindObjectsByType<SwimmerInput>()) input.enabled=false;
        var defender=roster.FieldPlayers.First(p=>p.Team!=player.Team);
        var rows=new System.Collections.Generic.List<string>();
        var origin=new Vector3(-3,0,-4);
        var body=ball.GetComponent<Rigidbody>();
        foreach(var trial in new[]{
            ("front",new Vector3(0,0,.47f),Vector3.zero,0),
            ("drifting",new Vector3(.03f,0,.54f),Vector3.forward*.65f,1),
            ("normal approach",new Vector3(0,0,1.28f),Vector3.zero,1),
            ("sprint approach",new Vector3(0,0,1.68f),Vector3.zero,2),
            ("pace match",new Vector3(.12f,0,1.25f),Vector3.forward*2.7f,2),
            ("left",new Vector3(-.43f,0,.37f),Vector3.zero,0),
            ("right",new Vector3(.49f,0,.25f),Vector3.zero,0),
            ("torso",new Vector3(0,0,.21f),Vector3.zero,1),
            ("backward",new Vector3(.20f,0,-.46f),Vector3.zero,1),
            ("opponent",new Vector3(0,0,.47f),Vector3.zero,0)})
        for(int repeat=0;repeat<3;repeat++)
        {
            if(!match.IsPlaying) match.EndRuleRestart();
            foreach(var p in roster.Members)
            {
                var point=new Vector3(p.Team==PrototypeTeam.Blue?-8.5f:8.5f,0,-8f+p.CapNumber*.5f);
                Place(p,point,Vector3.forward);
                p.Motor.SetMoveInput(Vector2.zero);
                p.GetComponent<SwimmerStamina>()?.RequestSprint(false);
            }
            var target=trial.Item1=="opponent" ? defender : player;
            Place(target,origin,Vector3.forward);
            ball.ResetForRestart(new Vector3(-7,0,1));
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            ball.ResetForRestart(origin+trial.Item2);
            body.linearVelocity=trial.Item3;
            if(trial.Item4>0) target.Motor.SetMoveInput(Vector2.up);
            if(trial.Item4==2) target.GetComponent<SwimmerStamina>().RequestSprint(true);
            var start=ball.PhysicsPosition;
            float began=Time.time;
            float gap=float.MaxValue;
            while(ball.Owner==null && Time.time-began<1.02f)
            {
                gap=Mathf.Min(gap,Vector3.Distance(Horizontal(ball.PhysicsPosition),Horizontal(target.Motor.Position)));
                await Awaitable.NextFrameAsync();
            }
            rows.Add($"{trial.Item1},{repeat+1},{ball.Owner==target.Interaction},{Time.time-began:F3},{gap:F3},{Vector3.Distance(start,ball.PhysicsPosition):F3}");
            target.Motor.SetMoveInput(Vector2.zero);
        }
        return "trial,repeat,target_owner,seconds,nearest_gap_m,ball_displacement_m\n"+string.Join("\n",rows);
    });

    public static Task<string> Passes() => InQuickMatch("Passes",async (match,ball)=>
    {
        var roster=Find<PrototypeRoster>();
        var selection=Find<PlayerSelection>();
        var a=roster.FieldPlayers.First(p=>p.Team==selection.HumanTeam);
        var b=roster.FieldPlayers.First(p=>p.Team==a.Team && p!=a);
        foreach(var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled=false;
        foreach(var input in Object.FindObjectsByType<SwimmerInput>()) input.enabled=false;
        var rows=new System.Collections.Generic.List<string>();
        int catches=0;
        ball.DryCaught+=_=>catches++;
        foreach(var delivery in new[]{PassDelivery.Dry,PassDelivery.Wet})
        foreach(float distance in new[]{3.5f,6.0f,8.5f})
        for(int repeat=0;repeat<2;repeat++)
        {
            foreach(var p in roster.Members)
            {
                Place(p,new Vector3(p.Team==PrototypeTeam.Blue?-8.5f:8.5f,0,-8f+p.CapNumber*.5f),Vector3.forward);
                p.Motor.SetMoveInput(Vector2.zero);
            }
            var origin=new Vector3(-2,0,-5);
            var direction=new Vector3(.24f,0,1).normalized;
            Place(a,origin,direction); Place(b,origin+direction*distance,repeat==0 ? -direction : Vector3.right);
            selection.Select(a);
            ball.ResetForRestart(origin+direction*.43f);
            await Until(()=>ball.Owner==a.Interaction,"Automatic feeder pickup",2);
            await Until(()=>!ball.IsGathering,"Feeder held",2);
            int before=catches;
            float now=Time.time;
            var accepted=ball.TryPass(a.Interaction,direction,10.5f,b.GetComponent<SwimmerPassing>(),.1f,1.45f,delivery);
            var didLand=false;
            bool launched=false;
            bool film=distance==6f && repeat==0;
            int frame=0;
            float nextFilm=0;
            string folder=Evidence+"PassFilm/"+delivery+"/";
            if(film) Directory.CreateDirectory(folder);
            while(accepted && ball.Owner!=b.Interaction && Time.time-now<2.6f)
            {
                launched|=ball.Owner==null;
                if(film && Time.time>=nextFilm)
                {
                    ScreenCapture.CaptureScreenshot(folder+$"frame-{frame++:D3}.png");
                    nextFilm=Time.time+.075f;
                }
                if(launched && !ball.IsAirborne)
                {
                    didLand=true;
                    var delta=Horizontal(ball.PhysicsPosition-b.Motor.Position);
                    if(delta.sqrMagnitude>.02f) b.Motor.SetMoveInput(Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*1.7f,1f));
                }
                await Awaitable.NextFrameAsync();
            }
            rows.Add($"{delivery},{distance:F1},{repeat+1},{accepted},{ball.Owner==b.Interaction},{catches>before},{didLand},{Time.time-now:F3}");
            b.Motor.SetMoveInput(Vector2.zero);
            if(film)
                for(int extra=0;extra<7;extra++)
                {
                    await Until(()=>Time.time>=nextFilm,"Physical reception advancing",2);
                    ScreenCapture.CaptureScreenshot(folder+$"frame-{frame++:D3}.png");
                    nextFilm=Time.time+.075f;
                }
        }
        return "type,distance,repeat,release_accepted,receiver_owner,dry_contact,splash,seconds\n"+string.Join("\n",rows);
    });

    public static Task<string> ReboundAndAI() => InQuickMatch("Rebound-AI",async (match,ball)=>
    {
        var roster=Find<PrototypeRoster>();
        var selection=Find<PlayerSelection>();
        var a=roster.FieldPlayers.First(p=>p.Team==selection.HumanTeam);
        var enemy=roster.FieldPlayers.First(p=>p.Team!=a.Team);
        var keeper=roster.Members.Single(p=>p.Team!=a.Team && !p.IsFieldPlayer);
        foreach(var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled=false;
        foreach(var ai in Object.FindObjectsByType<PrototypeGoalkeeper>()) ai.enabled=false;
        foreach(var input in Object.FindObjectsByType<SwimmerInput>()) input.enabled=false;
        foreach(var p in roster.Members) Place(p,new Vector3(p.Team==PrototypeTeam.Blue?-8.4f:8.4f,0,-8f+p.CapNumber*.55f),Vector3.forward);
        var goal=keeper.GetComponent<PrototypeGoalkeeper>().DefendedGoal;
        var forward=goal.transform.forward;
        var origin=goal.transform.position-forward*5.5f;
        Place(a,origin,forward); selection.Select(a);
        ball.ResetForRestart(origin+forward*.44f);
        await Until(()=>ball.Owner==a.Interaction,"Automatic shooter pickup",2);
        await Until(()=>!ball.IsGathering,"Shooter held",2);
        Require(ball.TryShoot(a.Interaction,15f,ShotType.Normal),"Shot accepted");
        await Until(()=>ball.Owner==null && ball.IsAirborne && goal.transform.InverseTransformPoint(ball.PhysicsPosition).z>=-2.7f,
            "Real projectile reached keeper corridor",2);
        var contact=ball.PhysicsPosition;
        Require(ball.TryDeflectContact(keeper.Interaction,contact,-forward*1.8f),"Staged keeper contact uses live deflection authority");
        Place(a,contact-forward*1.55f,forward);
        match.GameplayView.SnapToTarget();
        string folder=Evidence+"PickupFilm/";
        Directory.CreateDirectory(folder);
        float timeout=Time.time+3.5f,next=0;
        int frame=0;
        while(Time.time<timeout && (ball.Owner!=a.Interaction || ball.IsGathering))
        {
            if(Time.time>=next)
            {
                ScreenCapture.CaptureScreenshot(folder+$"frame-{frame++:D3}.png");
                next=Time.time+.08f;
            }
            if(ball.Owner==null && !ball.IsAirborne) a.Motor.SetMoveInput(new Vector2(forward.x,forward.z)*.6f);
            else a.Motor.SetMoveInput(Vector2.zero);
            await Awaitable.NextFrameAsync();
        }
        Require(ball.Owner==a.Interaction && !ball.IsGathering,
            $"Automatic rebound gathered. Phase {match.Phase}; owner {ball.Owner?.name}; ball {ball.PhysicsPosition:F2}; swimmer {a.Motor.Position:F2}.");
        var visual=a.GetComponentInChildren<ToduStudios.WaterPolo.WaterVisuals.RiggedSwimmerVisual>();
        float firstGripGap=Vector3.Distance(ball.transform.position,visual.EvaluatedBallGrip);
        for(int n=0;n<8;n++)
        {
            await Until(()=>Time.time>=next,"Advancing settled grip frames",2);
            ScreenCapture.CaptureScreenshot(folder+$"frame-{frame++:D3}.png");
            next=Time.time+.08f;
        }

        await Awaitable.EndOfFrameAsync();
        float contactGap=Vector3.Distance(ball.transform.position,visual.EvaluatedBallGrip);
        Require(contactGap<.063f,$"After .64 s held, rendered grip error {contactGap:F3} m; first sample {firstGripGap:F3} m.");

        Place(keeper,new Vector3(4,0,4),Vector3.forward);
        ball.ResetForRestart(keeper.Motor.Position+Vector3.forward*.48f);
        await Until(()=>ball.Owner==keeper.Interaction,"Automatic keeper surface recovery",2);
        ball.ResetForRestart(new Vector3(0,0,-5));
        Place(enemy,new Vector3(0,0,-7.6f),Vector3.forward);
        enemy.GetComponent<PrototypeSwimmerAI>().enabled=true;
        await Until(()=>ball.Owner==enemy.Interaction,"Unmodified tactical AI chased and automatically collected",4);
        return $"Physical shot and staged keeper deflection recovered by a field athlete. Rendered grip error {firstGripGap:F3} m at gather end and {contactGap:F3} m after the hold. Keeper surface recovery passed. Automatic opponent AI collected the second ball from 2.6 m. {frame} advancing capture samples.";
    });

    static async Task<string> InQuickMatch(string name, Func<PrototypeMatch, BallController, Task<string>> action)
    {
        Require(Application.isPlaying && Find<HubView>() != null, "Enter Play Mode from Boot");
        var app = HubApplication.Instance;
        var original = app.Progression;
        string before = HashProfile();
        app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
        Directory.CreateDirectory(Evidence);
        try
        {
            var hub = Find<HubView>();
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Play page");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Production arena");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro != null && intro.Active, "Production introduction");
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Production opening swim-up",34);
            var ball = Find<BallController>();
            Require(Find<PrototypeRoster>().Members.Count == 14 && Object.FindObjectsByType<BallController>().Length == 1,
                "Quick Match uses the production roster and one ball");
            string result = await action(match, ball);
            File.WriteAllText(Evidence + name + "-telemetry.txt", result);
            return result;
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            if (SceneManager.GetActiveScene().name == "MainLobby" && Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => !app.Busy && Find<HubView>()?.Service == original, "MainLobby restored with original profile service");
            Require(HashProfile() == before, "Real profile and backup preserved");
        }
    }

    static void Place(SwimmerIdentity player, Vector3 at, Vector3 facing) =>
        player.Motor.ResetPose(at, Quaternion.LookRotation(facing));
    static Vector3 Horizontal(Vector3 value) => Vector3.ProjectOnPlane(value, Vector3.up);
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static async Task Until(Func<bool> condition, string label, float seconds = 8)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (!condition())
        {
            Require(EditorApplication.timeSinceStartup < end, label);
            await Awaitable.NextFrameAsync();
        }
    }

    static string HashProfile() => string.Join(" ", new[] { HubApplication.SavePath, HubApplication.SavePath + ".bak" }
        .Select(path => File.Exists(path) ? Hash(path) : "absent"));

    static string Hash(string path)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    sealed class MemoryProfile : IProfileRepository
    {
        public LocalProfile Load() => null;
        public void Save(LocalProfile profile) { }
    }
}
