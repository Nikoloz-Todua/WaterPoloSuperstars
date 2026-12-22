#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using ToduStudios.WaterPolo.Hub;
using static ToduStudios.WaterPolo.Hub.HubWidgets;
using UIButton=UnityEngine.UI.Button;
using Clock=UnityEngine.Time;

namespace ToduStudios.WaterPolo
{
    public sealed partial class PreMatchPresentation
    {
        StudioSession studio;
        public bool IsStudio => studio!=null;
        public bool StudioSeeking => studio?.Seeking==true;
        public float StudioSeconds => studio?.Time ?? 0;
        public float StudioDuration => studio?.Length ?? 0;
        public string StudioShot => studio?.CurrentKey;

        // No recording buffer or simulation rewind. Recreate the presentation copies,
        // then feed the same director in fixed increments up to the requested frame.
        sealed class StudioSession
        {
            const int Fps=30;
            const float Step=1f/Fps;
            readonly PreMatchPresentation d;
            readonly List<(string Key,string Title,int Frame)> cuts=new();
            readonly List<(PreMatchStage Stage,int Frame)> stages=new();
            readonly float[] rates={.25f,.5f,1,2};
            int frame,end,chapter,index,rate=2,target=-1;
            float pending;
            bool paused,inspect,graphics=true,wasPlaying,leaving;
            Vector3 pivot;
            float yaw,pitch,distance;
            RectTransform ui,rail,fill,drawer,veil;
            TMP_Text shot,stamp,play,speed,status,cameraButton,artButton;
            CanvasGroup plate;
            BroadcastCameraSnapshot authored;
            public float Time=>frame*Step;
            public float Length=>end*Step;
            public bool Seeking=>target>=0;
            public string CurrentKey=>cuts[index].Key;

            public StudioSession(PreMatchPresentation director)
            {
                d=director;
                foreach(var stage in new[]{PreMatchStage.ArenaIntro,PreMatchStage.TeamWalkout,PreMatchStage.FormalLineup,
                    PreMatchStage.TeamApplause,PreMatchStage.CaptainExchange,PreMatchStage.CaptainGreetings,
                    PreMatchStage.PoolEntry,PreMatchStage.Warmup,PreMatchStage.HumanFormation,
                    PreMatchStage.OpponentFormation,PreMatchStage.MatchStartTransition})
                {
                    float seconds=d.Seconds(stage);
                    if(seconds<=0) continue;
                    stages.Add((stage,end));
                    string prefix="v"+((int)d.variant.id+1)+".";
                    void Cue(string id,string label,float local=0)
                    {
                        cuts.Add((prefix+id,label,end+Mathf.CeilToInt(local*Fps)));
                    }
                    foreach(var s in d.variant.ShotsFor(stage))
                        cuts.Add((s.id,s.name,end+Mathf.CeilToInt(s.start*seconds*Fps)));
                    switch(stage)
                    {
                        case PreMatchStage.CaptainGreetings:
                            Cue("cross","High-fives");
                            Cue("cross.pairs","Greeting pairs",seconds*.24f);
                            Cue("cross.overhead","Side exchange",seconds*.51f);
                            Cue("cross.wide","Final pairs",seconds*.78f);
                            break;
                        case PreMatchStage.PoolEntry:
                            Cue("entry","Pool entry");
                            if(!d.IsBroadcast)Cue("entry.deck","Deck approach",PrematchAquatic.TravelCut);
                            Cue("entry.water","Water contact",d.cast.Aquatic.PlannedTransit+2.9f);
                            break;
                        case PreMatchStage.Warmup:
                            Cue("practice","Warm-up");
                            if(!d.variant.HasSwimming) Cue("practice.swim","Water-level freestyle",d.variant.warmupEstablishSeconds);
                            Cue("practice.pass","Pass and receive",PrematchWarmup.PassCameraAt);
                            float load=d.variant.FirstShotAt+.64f*(int)d.human;
                            Cue("practice.shot","Fake and shot",load+.05f);
                            float keeper=load+d.variant.fakeSeconds+.57f;
                            float limit=d.variant.HasOpposition?seconds*.84f:seconds;
                            if(keeper<limit) Cue("practice.keeper","Keeper reaction",keeper);
                            if(d.variant.HasOpposition) Cue("practice.rivals","Opposing warm-up",limit);
                            break;
                        case PreMatchStage.HumanFormation:
                        case PreMatchStage.OpponentFormation:
                            string side=stage==PreMatchStage.HumanFormation?"human":"opponent";
                            Cue(side+".cards",side=="human"?"Human formation":"Opponent formation");
                            Cue(side+".seven",d.Team(side=="human"?d.human:d.opponent).displayName+" seven",seconds*.72f);
                            break;
                        case PreMatchStage.MatchStartTransition: Cue("sprint","Opening transition"); break;
                    }
                    end+=Mathf.CeilToInt(seconds*Fps);
                }
                end--;
            }

            public void Build()
            {
                var menu=UnityEngine.Object.FindAnyObjectByType<MatchMenuController>();
                if(menu) menu.enabled=false;
                foreach(var b in d.overlay.GetComponentsInChildren<UIButton>(true)) b.interactable=false;
                foreach(var t in d.overlay.GetComponentsInChildren<RectTransform>(true))
                    if(t.name is "AdvancePlate" or "AdvanceHint" or "IntroPause" or "SkipIntro" or "NextHint" or "ProgressTrack") t.gameObject.SetActive(false);
                d.progress.gameObject.SetActive(false);
                plate=d.overlay.GetComponent<CanvasGroup>();
                if(!plate)plate=d.overlay.AddComponent<CanvasGroup>();
                plate.blocksRaycasts=false;
                ui=Rect(d.overlay.transform.parent,"Presentation transport",0,0,1,1);
                var dark=new Color(.012f,.041f,.092f,.96f);
                var head=Panel(ui,"Studio monitor",.014f,.902f,.972f,.085f,dark);
                TMP_Text Control(RectTransform parent,string key,string title,float x,float w,Action action,bool primary=false)
                {
                    var button=Button(parent,"Studio"+key,title,x,.08f,w,.84f,action,primary?Palette[0]:Card);
                    button.navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
                    var label=button.GetComponentInChildren<TMP_Text>();
                    label.fontSizeMin=12;
                    label.fontSizeMax=25;
                    label.textWrappingMode=TextWrappingModes.NoWrap;
                    return label;
                }
                Control(head,"Library","FILMS",.005f,.072f,()=>Leave(false));
                Control(head,"Team","TEAM",.082f,.07f,()=>Leave(true));
                var name=Text(head,"Film",d.variant.displayName.ToUpperInvariant()+"   /   "+d.castingSeed,.165f,.05f,.294f,.9f,21,Cyan);
                name.fontSizeMin=12;
                shot=Text(head,"Shot","",.467f,.05f,.282f,.9f,22,Color.white,TextAlignmentOptions.Center);
                shot.fontSizeMin=12;
                cameraButton=Control(head,"Camera","INSPECT",.758f,.115f,ToggleCamera);
                artButton=Control(head,"Graphics","HIDE ART",.88f,.115f,()=>{graphics=!graphics;ApplyArt();});
                var bar=Panel(ui,"Transport strip",.014f,.014f,.972f,.095f,dark);
                Control(bar,"Restart","RESTART",.006f,.097f,()=>{paused=false;Seek(0);});
                Control(bar,"Previous","PREV",.109f,.073f,()=>Jump(index-1));
                Control(bar,"Replay","RETAKE",.188f,.094f,()=>Jump(index));
                Control(bar,"Next","NEXT",.288f,.072f,()=>Jump(index+1));
                play=Control(bar,"Play","PAUSE",.366f,.102f,Play,true);
                Control(bar,"Back","-1 F",.474f,.066f,()=>StepBy(-1));
                Control(bar,"Step","+1 F",.546f,.066f,()=>StepBy(1));
                speed=Control(bar,"Speed","1x",.618f,.071f,()=>rate=(rate+1)%rates.Length);
                Control(bar,"Shots","SHOTS",.695f,.09f,ShowShots,true);
                stamp=Text(bar,"Time","",.793f,.03f,.2f,.94f,22,Color.white,TextAlignmentOptions.Center);
                stamp.fontSizeMin=13;
                rail=Panel(ui,"Time rail",.022f,.116f,.956f,.013f,Card);
                fill=Panel(rail,"Playhead",0,0,1,1,Cyan);
                fill.pivot=new Vector2(0,.5f);
                foreach(var cue in cuts)
                    Panel(rail,"Cut",cue.Frame/(float)end,0,.0013f,1,Color.white);
                var track=Rect(ui,"StudioScrub",.022f,.105f,.956f,.044f);
                var hit=track.gameObject.AddComponent<UnityEngine.UI.Image>();
                hit.color=Color.clear;
                var scrub=track.gameObject.AddComponent<StudioScrub>();
                scrub.Commit=progress=>Seek(Mathf.RoundToInt(progress*end));
                drawer=Panel(ui,"Shot list",.022f,.148f,.956f,.74f,dark);
                int rows=(cuts.Count+2)/3;
                for(int i=0;i<cuts.Count;i++)
                {
                    int at=i;
                    var button=Button(drawer,"Cue."+cuts[i].Key,$"{i+1:00}   {cuts[i].Title}",
                        .012f+i%3*.327f,.985f-(i/3+1)*(.97f/rows),.32f,.92f/rows,
                        ()=>{ShowShots();Jump(at);},i%2==0?Card:new Color(.055f,.17f,.29f));
                    var label=button.GetComponentInChildren<TMP_Text>();
                    label.fontSizeMax=25;
                    label.fontSizeMin=12;
                    label.alignment=TextAlignmentOptions.Left;
                }
                drawer.gameObject.SetActive(false);
                veil=Panel(ui,"Seek status",0,.14f,1,.754f,Navy);
                status=Text(veil,"Seek label","",.1f,.35f,.8f,.30f,28,Cyan,TextAlignmentOptions.Center);
                veil.gameObject.SetActive(false);
                d.SamplePresentation();
                authored=d.gameplay.CaptureCameraPose();
            }

            void Leave(bool team)
            {
                if(HubApplication.Instance.Busy) return;
                leaving=true;
                HubApplication.Instance.LeavePreview(team);
            }

            void ShowShots()
            {
                if(Seeking) return;
                bool open=!drawer.gameObject.activeSelf;
                if(open) wasPlaying=!paused;
                paused=open || !wasPlaying;
                drawer.gameObject.SetActive(open);
            }

            void Play()
            {
                if(drawer.gameObject.activeSelf) ShowShots();
                if(frame>=end) { paused=false;Seek(0); }
                else paused=!paused;
            }

            void Jump(int to)
            {
                Seek(cuts[Mathf.Clamp(to,0,cuts.Count-1)].Frame);
            }

            void StepBy(int count)
            {
                paused=true;
                Seek(Mathf.Clamp(frame+count,0,end));
            }

            void ApplyArt()
            {
                plate.alpha=graphics?1:0;
                d.formation?.SetVisible(graphics);
                artButton.text=graphics?"HIDE ART":"SHOW ART";
            }

            void Seek(int to)
            {
                if(leaving || Seeking) return;
                target=to;
                pending=0;
                if(to>=frame) return;
                // Discard every mutable prop, IK and drill state together. Never recreate
                // the arena or touch the gameplay clock, ball or roster.
                d.entryEffects?.EndCeremonyEffects();
                d.warmup?.Dispose();d.warmup=null;
                d.formation?.Dispose();d.formation=null;
                d.broadcastSequence?.Dispose();d.broadcastSequence=null;
                d.cast.Dispose();
                d.CreateCast();
                if(d.IsBroadcast)d.coaches?.PlacePoolside();else d.coaches?.BeginCeremony();
                d.matchup?.ResetPlate();
                frame=index=chapter=0;
                d.lastPresented=d.started=0;
                d.Enter(PreMatchStage.ArenaIntro);
                d.SamplePresentation(to==0);
                authored=d.gameplay.CaptureCameraPose();
            }

            void AdvanceFrame(bool draw)
            {
                frame++;
                if(chapter+1<stages.Count && frame==stages[chapter+1].Frame)
                {
                    d.Enter(stages[++chapter].Stage);
                    ApplyArt();
                }
                if(index+1<cuts.Count && frame>=cuts[index+1].Frame) index++;
                d.SamplePresentation(draw);
            }

            public void Tick()
            {
                if(leaving) return;
                var k=Keyboard.current;
                if(k!=null && k.escapeKey.wasPressedThisFrame)
                {
                    if(drawer.gameObject.activeSelf) ShowShots();
                    else Leave(false);
                    return;
                }
                if(k!=null && !Seeking && !drawer.gameObject.activeSelf)
                {
                    if(k.hKey.wasPressedThisFrame) ui.gameObject.SetActive(!ui.gameObject.activeSelf);
                    if(k.spaceKey.wasPressedThisFrame) Play();
                    if(k.leftArrowKey.wasPressedThisFrame) StepBy(-1);
                    if(k.rightArrowKey.wasPressedThisFrame) StepBy(1);
                    if(k.iKey.wasPressedThisFrame) ToggleCamera();
                }
                RestoreLens();
                if(Seeking)
                {
                    ui.gameObject.SetActive(true);
                    int limit=Mathf.Min(target,frame+40);
                    while(frame<limit) AdvanceFrame(frame+1==target);
                    if(frame==target)
                    {
                        target=-1;
                        d.entryEffects?.EndCeremonyEffects();
                        ApplyArt();
                    }
                    else status.text=$"CUEING   /   {100*frame/target}%";
                }
                else if(!paused && frame<end)
                {
                    pending+=Mathf.Min(.1f,Clock.unscaledDeltaTime)*rates[rate];
                    while(pending>=Step && frame<end)
                    {
                        pending-=Step;
                        AdvanceFrame(pending<Step || frame+1==end);
                    }
                }
                if(frame==end) paused=true;
                if(d.IsBroadcast)d.UpdateBroadcastAudio(paused||Seeking);
                authored=d.gameplay.CaptureCameraPose();
                if(inspect && !Seeking) Inspect();
                veil.gameObject.SetActive(Seeking);
                shot.text=d.Stage==PreMatchStage.Warmup ? d.CurrentShot : cuts[index].Title;
                stamp.SetText("{0:1} s   /   {1:1} s",Time,Length);
                play.text=paused?"PLAY":"PAUSE";
                speed.text=rate switch {0=>"0.25x",1=>"0.5x",2=>"1x",_=>"2x"};
                fill.localScale=new Vector3(frame/(float)end,1,1);
            }

            void RestoreLens()
            {
                d.lens.transform.SetPositionAndRotation(authored.position,authored.rotation);
                d.lens.fieldOfView=authored.fieldOfView;
            }

            void ToggleCamera()
            {
                inspect=!inspect;
                cameraButton.text=inspect?"DIRECTED":"INSPECT";
                if(!inspect) return;
                Vector3 forward=authored.rotation*Vector3.forward;
                distance=d.Stage switch
                {
                    PreMatchStage.CaptainExchange=>2.55f,
                    PreMatchStage.CaptainGreetings=>3.6f,
                    PreMatchStage.ArenaIntro when d.currentShot?.subject==PrematchSubject.Official=>2.25f,
                    PreMatchStage.ArenaIntro or PreMatchStage.HumanFormation or PreMatchStage.OpponentFormation=>22f,
                    _=>4f
                };
                pivot=authored.position+forward*distance;
                yaw=authored.rotation.eulerAngles.y;
                pitch=Mathf.DeltaAngle(0,authored.rotation.eulerAngles.x);
            }

            void Inspect()
            {
                var mouse=Mouse.current;
                if(mouse!=null && !drawer.gameObject.activeSelf)
                {
                    var motion=mouse.delta.ReadValue();
                    if(mouse.rightButton.isPressed)
                    {
                        yaw+=motion.x*.22f;
                        pitch=Mathf.Clamp(pitch-motion.y*.20f,-84f,87f);
                    }
                    if(mouse.middleButton.isPressed)
                        pivot-=Quaternion.Euler(pitch,yaw,0)*(Vector3)motion*(distance*.0014f);
                    distance=Mathf.Clamp(distance*Mathf.Exp(-mouse.scroll.ReadValue().y*.0014f),.3f,55f);
                }
                var rotation=Quaternion.Euler(pitch,yaw,0);
                d.lens.transform.SetPositionAndRotation(pivot-rotation*Vector3.forward*distance,rotation);
            }
        }
    }
}
#endif
