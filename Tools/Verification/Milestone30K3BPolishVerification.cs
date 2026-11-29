using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEngine;
using Object=UnityEngine.Object;

public static class Milestone30K3BPolishVerification
{
    const string Folder="docs/Evidence/Milestone30K3BPolish/";
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Read(object obj,string name)=>obj.GetType().GetProperty(name,Hidden).GetValue(obj);
    static object Field(object obj,string name)=>obj.GetType().GetField(name,Hidden).GetValue(obj);

    public static bool Start()=>UnityEditor.EditorApplication.ExecuteMenuItem(
        "Tools/Water Polo/Test Lab/Ceremonial Interactions/Full Team Moving Greetings");

    static async Task Until(Func<bool> ready,string reason,float seconds=48f)
    {
        float deadline=Time.realtimeSinceStartup+seconds;
        while(!ready())
        {
            if(!Application.isPlaying || Time.realtimeSinceStartup>deadline) throw new InvalidOperationException(reason);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Shot(string name)
    {
        Directory.CreateDirectory(Folder);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder+name+".png"));
        int frame=Time.frameCount;
        await Until(()=>Time.frameCount>=frame+3,"Advancing Game View");
    }

    public static async Task<object> Run()
    {
        var intro=Object.FindAnyObjectByType<PreMatchPresentation>();
        var match=Object.FindAnyObjectByType<PrototypeMatch>();
        if(HubMatchBridge.Active) throw new InvalidOperationException("Use the isolated production Test Lab.");
        await Until(()=>intro.Stage==PreMatchStage.CaptainGreetings && intro.StageElapsed>2.82f,"Form moving lines");
        await Shot("01-Both-Lines-Forming");
        await Until(()=>intro.Stage==PreMatchStage.CaptainGreetings && intro.StageElapsed>4.18f,"Opposing walking");
        await Shot("02-Moving-Contacts");
        await Until(()=>intro.Stage==PreMatchStage.CaptainGreetings && intro.StageElapsed>6.62f,"Elevated contact view");
        int earlierContacts=intro.MovingGreetings;
        await Until(()=>intro.Stage==PreMatchStage.CaptainGreetings && intro.MovingGreetings>earlierContacts,"Central contact round");
        await Shot("03-Palm-Contact");
        await Until(()=>intro.Stage==PreMatchStage.CaptainGreetings && intro.StageElapsed>12.75f,"Both lines pass");
        await Shot("04-Procession-Destinations");
        int expected=intro.ExpectedMovingGreetings, attempted=intro.AttemptedMovingGreetings, contacts=intro.MovingGreetings, transfers=intro.PennantTransfers;
        var cast=Field(intro,"cast");
        var aquatic=Read(cast,"Aquatic");
        await Until(()=>intro.Stage==PreMatchStage.PoolEntry,"Follow into pool stage");
        float transit=(float)Read(aquatic,"TransitSeconds");
        if(transit<=0f) throw new InvalidOperationException("Procession must continue through the dry venue route.");
        await Until(()=>intro.StageElapsed>=transit-.2f,"Team facility sections");
        await Shot("05-Facility-Sections");
        await Until(()=>intro.StageElapsed>=transit+3.46f,"Human entry");
        await Shot("06-Human-Long-Edge");
        await Until(()=>intro.StageElapsed>=transit+3.88f,"Opponent entry");
        await Shot("07-Opponent-Long-Edge");
        await Until(()=>intro.StageElapsed>=transit+4.59f,"Overhead for both entry sections");
        await Shot("08-Overhead-Long-Edge-Entry");
        await Until(()=>intro.StageElapsed>=transit+12.1f,"Independent swimming");
        await Shot("09-Independent-Halves");
        var geometry=Read(aquatic,"Venue");
        var along=(Vector3)Field(geometry,"Along");
        var across=(Vector3)Field(geometry,"Across");
        var bounds=(Bounds)Field(geometry,"Water");
        var halves=(float[])Field(geometry,"Half");
        var teams=(Array)Field(cast,"teams");
        float minHalf=100f,margin=100f;
        for(int side=0;side<2;side++)
        foreach(var athlete in (Array)teams.GetValue(side))
        {
            var position=((Transform)Field(athlete,"Root")).position-bounds.center;
            minHalf=Mathf.Min(minHalf,Vector3.Dot(position,along)*halves[side]);
            margin=Mathf.Min(margin,(float)Field(geometry,"Width")-Mathf.Abs(Vector3.Dot(position,across)));
        }
        int entries=intro.PoolEntryContacts;
        var sideEntries=Enumerable.Range(0,2).Select(i=>(int)aquatic.GetType().GetMethod("SideContacts",Hidden).Invoke(aquatic,new object[]{i})).ToArray();
        var lanes=((Array)Field(aquatic,"lanes")).Cast<Array>().SelectMany(team=>team.Cast<object>()).ToArray();
        int underwater=lanes.Count(lane=>(bool)Field(lane,"Bubbles"));
        int surfaced=lanes.Count(lane=>(bool)Field(lane,"Surfaced"));
        float clock=match.Clock.Remaining;
        intro.SkipAll();
        await Until(()=>match.IsPeriodSprint && !intro.Active && intro.CastCount==0,"Clean skip",2f);
        bool stoppedClock=match.Clock.Remaining==clock;
        await Until(()=>match.SprintOff.Starts==1,"Single opening sprint",7f);
        return new { expected,attempted,contacts,transfers,transit,entries,sideEntries,underwater,surfaced,minHalf,margin,
            stoppedClock,sprint=match.SprintOff.Starts,cameraRestored=!match.GameplayView.CinematicOverride };
    }
}
