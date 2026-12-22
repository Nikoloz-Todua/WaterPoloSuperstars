using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Reflection;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
public static class ChampionshipBroadcastVerification
{
    const string Output="docs/Evidence/Milestone33B2B/";
    const string Frames="Temp/33B2B/Recording/";
    static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
    static async Task Until(Func<bool> predicate,string name,float seconds=90)
    {double deadline=EditorApplication.timeSinceStartup+seconds;while(!predicate()){if(EditorApplication.timeSinceStartup>deadline)throw new Exception(name);await Awaitable.NextFrameAsync();}}
    static async Task Shot(string file){ScreenCapture.CaptureScreenshot(Output+file+".png");await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();}
    public static async Task<string> Record()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Start Boot in advancing Play Mode before recording.");
        using var view=new TemporaryGameViewSize(1280,720);
        await Until(()=>HubApplication.Instance!=null&&Find<HubView>()!=null&&!HubApplication.Instance.Busy,"Boot lobby");
        var app=HubApplication.Instance;var original=app.Progression;var oldVariant=PrematchVariantOverride.RequestedVariant;int oldSeed=PrematchVariantOverride.RequestedSeed;
        Directory.CreateDirectory(Output);Directory.CreateDirectory(Frames);
        var observations=new List<string>();var timestamps=new List<string>();
        int frames=0;int transfers=0,contacts=0,greeting=0,entries=0,passes=0,catches=0,shots=0,saves=0;
        float origin=0,next=0;PreMatchStage previous=PreMatchStage.Complete;
        app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
        try
        {
            PrematchVariantOverride.Force(0);PrematchVariantOverride.SetSeed(4871);
            await Task.Delay(350);
            Find<HubView>().home.play.onClick.Invoke();await Until(()=>Object.FindObjectsByType<Button>().Any(b=>b.name=="Mode_quick"),"Quick Match button");
            await Task.Delay(350);
            Object.FindObjectsByType<Button>().Single(b=>b.name=="Mode_quick").onClick.Invoke();
            Time.captureDeltaTime=0;
            await Until(()=>SceneManager.GetActiveScene().name=="OlympicMatchArena"&&Find<PreMatchPresentation>()?.Active==true,"saved production cinematic");
            var intro=Find<PreMatchPresentation>();var match=Find<PrototypeMatch>();origin=match.PresentationTime-intro.StageElapsed;
            observations.Add($"Variant={intro.CurrentVariantId}; seed={intro.PresentationSeed}; cast={intro.CastCount}; Screen={Screen.width}x{Screen.height}");
            double wall=EditorApplication.timeSinceStartup;
            while(intro.Active||!match.IsPlaying||match.AwaitingOpeningPossession)
            {
                float t=match.PresentationTime-origin;
                if(intro.Stage!=previous){observations.Add($"Stage {intro.Stage} at {t:F3}s clock={match.Clock.Remaining:F3}");previous=intro.Stage;File.WriteAllLines(Output+"Runtime-progress.txt",observations);}
                transfers=Math.Max(transfers,intro.PennantTransfers);contacts=Math.Max(contacts,intro.MovingGreetings);greeting=Math.Max(greeting,intro.Greetings-intro.MovingGreetings);entries=Math.Max(entries,intro.PoolEntryContacts);
                passes=Math.Max(passes,intro.WarmupPasses);catches=Math.Max(catches,intro.WarmupCatches);shots=Math.Max(shots,intro.WarmupShots);saves=Math.Max(saves,intro.WarmupSaves);
                if(t>=next){ScreenCapture.CaptureScreenshot(Frames+$"{frames:D05}.png");timestamps.Add($"{frames},{t:F5}");frames++;next=(Mathf.Floor(t*15f)+1f)/15f;}
                if(EditorApplication.timeSinceStartup-wall>450)throw new Exception("Presentation did not reach live possession");
                await Awaitable.NextFrameAsync();
            }
            await Shot("Live-Gameplay");
            float finish=match.PresentationTime-origin;
            for(int i=0;i<30;i++){if(i%2==0){ScreenCapture.CaptureScreenshot(Frames+$"{frames:D05}.png");timestamps.Add($"{frames},{match.PresentationTime-origin:F5}");frames++;}await Awaitable.NextFrameAsync();}
            observations.Add($"Complete at {finish:F3}s; pennantTransfers={transfers}; captainGreeting={greeting}; movingHighFives={contacts}; poolEntries={entries}; warmupPasses={passes}; catches={catches}; shots={shots}; saves={saves}; reserves={Find<PoolsideReserveBenches>().Count}; live={match.IsPlaying}; authoritativeBalls={Object.FindObjectsByType<BallController>().Length}; clocks={match.Clock.Remaining:F3}; productionCastRemaining={GameObject.Find("Prematch visual cast")!=null}; frames={frames}");
            Time.captureDeltaTime=0;File.WriteAllLines(Output+"Runtime-progress.txt",observations);File.WriteAllLines(Frames+"timestamps.csv",timestamps);
            return string.Join("\n",observations);
        }
        finally
        {
            Time.captureDeltaTime=0;File.WriteAllLines(Frames+"timestamps.csv",timestamps);PrematchVariantOverride.Force(oldVariant);PrematchVariantOverride.SetSeed(oldSeed);
            if(SceneManager.GetActiveScene().name=="OlympicMatchArena")app.ReturnToLobby(true);
            await Until(()=>!app.Busy,"match closed");app.UseVerificationProfile(original);app.OpenLobby();await Until(()=>!app.Busy&&Find<HubView>()?.Service==original,"original lobby restored");
        }
    }
    sealed class TemporaryGameViewSize:IDisposable
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        readonly EditorWindow window;readonly PropertyInfo selection;readonly object group;readonly int previous,temporary;
        public TemporaryGameViewSize(int width,int height)
        {
            var assembly=typeof(UnityEditor.Editor).Assembly;var type=assembly.GetType("UnityEditor.GameView");window=EditorWindow.GetWindow(type);
            selection=type.GetProperty("selectedSizeIndex",Flags);var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
            var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance",Flags).GetValue(null);
            group=sizesType.GetMethod("GetGroup",Flags).Invoke(sizes,new[]{type.GetProperty("currentSizeGroupType",Flags).GetValue(window)});
            var size=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),width,height,"33B2B temporary recording");
            previous=(int)selection.GetValue(window);group.GetType().GetMethod("AddCustomSize",Flags).Invoke(group,new[]{size});
            temporary=(int)group.GetType().GetMethod("GetTotalCount",Flags).Invoke(group,null)-1;selection.SetValue(window,temporary);window.Focus();
        }
        public void Dispose(){selection.SetValue(window,previous);group.GetType().GetMethod("RemoveCustomSize",Flags).Invoke(group,new object[]{temporary});}
    }
    sealed class MemoryProfile:IProfileRepository{string content;public LocalProfile Load()=>content==null?null:LocalProfileCodec.FromJson(content);public void Save(LocalProfile profile)=>content=JsonUtility.ToJson(profile);}
}

