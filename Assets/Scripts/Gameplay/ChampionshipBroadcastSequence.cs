using System;
using System.Collections.Generic;
using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;
using Athlete=ToduStudios.WaterPolo.PrematchCast.Athlete;

namespace ToduStudios.WaterPolo
{
    /// <summary>Edited Grand Opening coverage using the existing cast, rig, ball mesh and match clock.</summary>
    internal sealed class ChampionshipBroadcastSequence : IDisposable
    {
        readonly ChampionshipBroadcastSettings config;
        readonly PrematchCast cast;
        readonly VenueIntroductionAnchors anchors;
        readonly PrototypeMatch match;
        readonly PoolBounds pool;
        readonly Camera lens;
        readonly PrematchTeamIdentity homeTeam,awayTeam;
        readonly PrototypeTeam home,away;
        readonly Athlete captain,second,last,rivalFirst,rivalSecond;
        readonly Athlete[] ahead=new Athlete[6];
        readonly List<Athlete> visible=new(7);
        readonly Transform[] balls=new Transform[17];
        readonly float radius;
        readonly Vector3 ballPoint;
        readonly int seed;
        readonly ChampionshipWalkoutOutfits outfits;
        Athlete shownName;
        PrototypeTeam shownTeam;
        bool hasName;
        const float WalkCut=9f;

        public ChampionshipBroadcastSequence(ChampionshipBroadcastSettings config,PrematchCast cast,VenueIntroductionAnchors anchors,
            PrototypeMatch match,PoolBounds pool,Camera lens,PrototypeTeam home,PrototypeTeam away,PrematchTeamIdentity homeTeam,
            PrematchTeamIdentity awayTeam,BallController source,int seed,TMPro.TMP_FontAsset font)
        {
            this.config=config;this.cast=cast;this.anchors=anchors;this.match=match;this.pool=pool;this.lens=lens;
            this.home=home;this.away=away;this.homeTeam=homeTeam;this.awayTeam=awayTeam;this.seed=seed;
            var line=cast.StartingLine(home);captain=cast.Captain(home);second=line[1+seed%5];last=line[1+(seed+2)%5];
            int at=0;foreach(var actor in line)if(actor!=last)ahead[at++]=actor;
            rivalFirst=cast.Captain(away);rivalSecond=cast.StartingLine(away)[1+(seed+1)%5];
            radius=source.Radius;ballPoint=match.PeriodCenter+Vector3.up*.45f;
            outfits=new ChampionshipWalkoutOutfits(cast,home,homeTeam,awayTeam,font);
            var visual=source.transform.Find("Visual");
            if(visual && visual.TryGetComponent<MeshFilter>(out var filter) && visual.TryGetComponent<MeshRenderer>(out var renderer))
            for(int i=0;i<balls.Length;i++)
            {
                var holder=new GameObject("Broadcast visual ball "+i).transform;holder.SetParent(cast.PresentationRoot,false);
                var model=new GameObject("Production ball skin",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                model.SetParent(holder,false);model.localScale=visual.lossyScale;
                model.localPosition=-Vector3.Scale(filter.sharedMesh.bounds.center,model.localScale);
                model.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;model.GetComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
                holder.gameObject.SetActive(false);balls[i]=holder;
            }
        }

        public void PresentOutfits(PreMatchStage stage,bool draw)=>outfits.Present(stage,draw);
        public void Dispose()=>outfits.Dispose();

        public Athlete Featured(float t)=>t<6.65f?captain:t<WalkCut?second:t<config.homeWalkoutSeconds?last:
            t<config.homeWalkoutSeconds+2.8f?rivalFirst:rivalSecond;
        public bool Sample(PreMatchStage stage,float t,float timeline,float delta)
        {
            if(stage==PreMatchStage.ArenaIntro)
            {
                visible.Clear();cast.StageBroadcastWalkout(stage,timeline,delta,visible);
                VisualBall(0,ballPoint);HideBalls(1);
                Display(captain,home);
                return true;
            }
            if(stage==PreMatchStage.TeamWalkout)
            {
                Walkout(t,timeline,delta);return true;
            }
            if(stage!=PreMatchStage.FormalLineup)HideBalls(0);
            return false;
        }
        public void SampleLineup(float t)
        {
            int index=0;
            foreach(var side in new[]{home,away})foreach(var actor in cast.StartingLine(side))
                VisualBall(index++,actor.Mark+actor.Root.forward*.39f+Vector3.up*radius);
            for(int i=0;i<cast.Officials.Count;i++)
            {
                var official=cast.Officials[i];var hand=cast.OfficialHand(i);
                if(hand!=null&&hand.Ready)
                {
                    var point=official.position+official.forward*.30f+official.right*.20f+Vector3.up*1.04f;
                    hand.Align(point,Vector3.up,official.forward,official.position+official.right*.4f+Vector3.up*.83f,.88f,.38f,true);
                    hand.Close(.65f);VisualBall(index++,hand.Position+hand.Normal*radius);
                }
            }
            HideBalls(index);
        }
        void VisualBall(int i,Vector3 position)
        {if(i>=balls.Length||!balls[i])return;balls[i].gameObject.SetActive(true);balls[i].position=position;}
        void HideBalls(int from){for(int i=from;i<balls.Length;i++)if(balls[i])balls[i].gameObject.SetActive(false);}
        void HoldBall(Athlete actor,int index)
        {
            var hand=actor.LeftPalm;if(!hand.Ready)return;
            var root=actor.Root;
            var point=actor.Chest.position-root.right*.25f+root.forward*.24f-Vector3.up*.43f;
            hand.Align(point,Vector3.up,root.forward,root.position-root.right*.44f+Vector3.up*.85f,.96f,.48f,true);
            hand.Close(.68f);VisualBall(index,hand.Position+hand.Normal*radius);
        }
        void Display(Athlete actor,PrototypeTeam side)
        {
            if(hasName&&shownName==actor&&shownTeam==side)return;
            shownName=actor;shownTeam=side;hasName=true;
            var team=side==home?homeTeam:awayTeam;
            var display=anchors.crest;if(!display)return;
            display.Present(side,team.crest);
            display.teamCaption.text=string.IsNullOrWhiteSpace(actor.DisplayName)?$"{team.emblem}  #{actor.Cap:00}":actor.DisplayName.ToUpperInvariant();
            if(!team.crest&&display.fallback)display.fallback.text=team.displayName.ToUpperInvariant();
        }
        Vector3 Portal=>anchors.championshipEntrance.position;
        Vector3 EntranceFeet(float time)
        {
            float s=Mathf.Max(0,time);var entrance=Portal;
            var initial=entrance+new Vector3(-1.83f,.02f,-1.04f);
            var bend=entrance+new Vector3(-.64f,.02f,-1.04f);
            if(s<.72f)return Vector3.Lerp(initial,bend,s/.72f);
            float walk=s-.72f;
            return bend+Vector3.forward*(walk*config.walkSpeed)+Vector3.right*(Mathf.Max(0,walk-1.65f)*.56f);
        }
        void Walk(Athlete actor,Vector3 feet,Vector3 facing,float time,float gesture=-1,int kind=1)
        {
            actor.Pose(feet,facing,time,1f,0,true,true);
            if(gesture>0&&gesture<1){actor.LookAt(feet+facing+actor.Root.right*2f,Mathf.Sin(gesture*Mathf.PI)*.63f);actor.Gesture(gesture,kind);}
        }
        void Emerging(Athlete actor,float when,float timeline,float gesture=-1,int kind=1)
        {
            var feet=EntranceFeet(when);var facing=(EntranceFeet(when+.02f)-EntranceFeet(when-.02f)).normalized;
            Walk(actor,feet,facing,timeline,gesture,kind);
        }
        void Walkout(float t,float timeline,float delta)
        {
            visible.Clear();
            if(t<WalkCut)
            {
                if(t>=2.85f)visible.Add(captain);if(t>=6.65f)visible.Add(second);
                cast.StageBroadcastWalkout(PreMatchStage.TeamWalkout,timeline,delta,visible);HideBalls(2);
                if(t>=2.85f){Emerging(captain,t-2.85f,timeline,(t-4.45f)/1.5f);HoldBall(captain,0);}else HideBalls(0);
                if(t>=6.65f){Emerging(second,t-6.65f,timeline,(t-7.68f)/1.05f,2);HoldBall(second,1);}
                Display(t>=6.65f?second:captain,home);return;
            }
            if(t<config.homeWalkoutSeconds)
            {
                visible.Add(last);visible.AddRange(ahead);cast.StageBroadcastWalkout(PreMatchStage.TeamWalkout,timeline,delta,visible);
                float elapsed=t-WalkCut;var point=Portal+new Vector3(-3.75f,.02f,4.4f)+Vector3.forward*(elapsed*config.walkSpeed);
                Walk(last,point,Vector3.forward,timeline);HoldBall(last,0);HideBalls(1);
                for(int i=0;i<ahead.Length;i++)
                {
                    float variation=Mathf.Sin((seed%97+i*13.7f))*.08f;
                    var pos=point+Vector3.forward*(config.teammateForward[i]+elapsed*config.walkSpeed*variation)+Vector3.right*config.teammateSide[i];
                    Walk(ahead[i],pos,Vector3.forward,timeline+i*.19f);
                    ahead[i].LookAt(pos+Vector3.forward*2f+Vector3.right*Mathf.Sin(t*.7f+i),.2f);
                }
                Display(last,home);return;
            }
            float awayTime=t-config.homeWalkoutSeconds;
            if(awayTime<4.2f)
            {
                var actor=awayTime<2.8f?rivalFirst:rivalSecond;visible.Add(actor);
                cast.StageBroadcastWalkout(PreMatchStage.TeamWalkout,timeline,delta,visible);
                float local=awayTime<2.8f?awayTime+.7f:awayTime-2.8f+.7f;
                Emerging(actor,local,timeline,(local-1.1f)/1.2f,awayTime<2.8f?1:2);HoldBall(actor,0);HideBalls(1);Display(actor,away);
            }
            else
            {
                visible.Add(rivalSecond);foreach(var actor in cast.StartingLine(away))if(actor!=rivalSecond)visible.Add(actor);
                cast.StageBroadcastWalkout(PreMatchStage.TeamWalkout,timeline,delta,visible);
                var point=Portal+new Vector3(-3.75f,.02f,6.5f)+Vector3.forward*((awayTime-4.2f)*config.walkSpeed);
                Walk(rivalSecond,point,Vector3.forward,timeline);HoldBall(rivalSecond,0);HideBalls(1);
                int i=0;foreach(var actor in visible)if(actor!=rivalSecond)
                {Walk(actor,point+Vector3.forward*config.teammateForward[i]+Vector3.right*config.teammateSide[i],Vector3.forward,timeline+i*.14f);i++;}
                Display(rivalSecond,away);
            }
        }
        public bool Frame(PreMatchStage stage,float t,float progress)
        {
            if(stage==PreMatchStage.ArenaIntro){Orbit(t);return true;}
            if(stage==PreMatchStage.TeamWalkout){FrameWalkout(t);return true;}
            if(stage==PreMatchStage.FormalLineup){FrameLineup(t);return true;}
            if(stage==PreMatchStage.CaptainExchange||stage==PreMatchStage.CaptainGreetings)
            {
                var pair=(cast.Captain(home).Root.position+cast.Captain(away).Root.position)*.5f;
                bool greeting=stage==PreMatchStage.CaptainGreetings;
                var target=greeting&&progress>.24f&&progress<.78f?pair:cast.Centre+Vector3.right*.80f;
                target.y=cast.Centre.y+1.1f;
                float back=greeting?progress>.24f&&progress<.78f?4.5f:9f:progress<.28f?5.7f:3.9f;
                Shot(target+Vector3.right*back+Vector3.up*(greeting?1.1f:.36f)+Vector3.forward*(greeting?1.2f:.65f),target,greeting?54:47);return true;
            }
            return false;
        }
        void Orbit(float t)
        {
            config.SampleOrbit(t,out float yaw,out float height,out float distance,out var screen);
            Vector3 goalA=match.Team(PrototypeTeam.Blue).AttackDirection.normalized;
            Vector3 forward=Quaternion.AngleAxis(yaw,Vector3.up)*goalA;
            Vector3 eye=ballPoint-forward*distance;eye.y=pool.Waterline+height;
            float vertical=Camera.HorizontalToVerticalFieldOfView(config.horizontalFov,lens.aspect);
            var rotation=Quaternion.LookRotation(ballPoint-eye,Vector3.up);
            float d=Vector3.Distance(eye,ballPoint),tan=Mathf.Tan(vertical*.5f*Mathf.Deg2Rad);
            var focus=ballPoint+(rotation*Vector3.right)*((.5f-screen.x)*2*d*tan*lens.aspect)+(rotation*Vector3.up)*((screen.y-.5f)*2*d*tan);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye,Vector3.up));lens.fieldOfView=vertical;
        }
        static float Ease(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        void Shot(Vector3 eye,Vector3 target,float fov)
        {lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye,Vector3.up));lens.fieldOfView=fov;}
        void Front(float t,Athlete focus,float push)
        {
            var p=Portal;float dolly=Ease(t/2.5f);
            Vector3 eye=p+new Vector3(Mathf.Lerp(-3.76f,0,dolly),2.12f,Mathf.Lerp(10.34f,8f,dolly));
            Vector3 look=p+Vector3.up*1.98f;
            if(focus!=null)
            {
                var actor=focus.Root.position;
                Vector3 close=actor+new Vector3(-.25f,1.42f,3.15f);
                eye=Vector3.Lerp(eye,close,push);look=Vector3.Lerp(look,actor+Vector3.up*1.37f,push);
            }
            Shot(eye,look,Mathf.Lerp(45f,37f,push));
        }
        void FrameWalkout(float t)
        {
            if(t<4.3f){Front(t,null,0);return;}
            if(t<6.3f){Front(3f,captain,Ease((t-4.3f)/.4f));return;}
            if(t<7.3f){Front(3f,captain,1-Ease((t-6.3f)/1f));return;}
            if(t<WalkCut){Front(3f,second,.83f);return;}
            if(t<config.homeWalkoutSeconds){Rear(last,t-WalkCut);return;}
            float local=t-config.homeWalkoutSeconds;
            if(local<2.8f){Front(3f,rivalFirst,.63f+Ease(local/.6f)*.22f);return;}
            if(local<4.2f){Front(3f,rivalSecond,.74f);return;}
            Rear(rivalSecond,3.6f+(local-4.2f)*1.1f);
        }
        void Rear(Athlete actor,float t)
        {
            var p=actor.Root.position;
            // Start slightly ahead, pass through profile and then orbit behind without crossing the body.
            float angle=Mathf.Lerp(52f,93f,Ease(t/2.5f));
            if(t>=2.5f)angle=Mathf.Lerp(93f,180f,Ease((t-2.5f)/1.1f));
            float rear=Ease((t-3.6f)/2.4f);
            float distance=Mathf.Lerp(3.05f,7.8f,rear);
            var offset=Quaternion.AngleAxis(-angle,Vector3.up)*Vector3.forward*distance;
            var eye=p+offset+Vector3.up*Mathf.Lerp(1.55f,2.4f,rear);
            eye.z=Mathf.Max(eye.z,Portal.z+.7f);
            var look=p+Vector3.up*Mathf.Lerp(1.27f,1.02f,rear)+Vector3.forward*(rear*3.6f);
            Shot(eye,look,Mathf.Lerp(39f,53f,rear));
        }
        void FrameLineup(float t)
        {
            var c=cast.Centre;
            if(t<2f){Shot(c+new Vector3(Mathf.Lerp(19f,17.5f,Ease(t/2)),3.5f,0),c+Vector3.up*.95f,47f);return;}
            if(t<5.5f){float local=Ease((t-2f)/3.5f);var p=c+Vector3.forward*Mathf.Lerp(3.3f,5.35f,local);Shot(p+new Vector3(8f,2.15f,-.6f),p+Vector3.up*.92f,43f);return;}
            if(t<8f){float local=Ease((t-5.5f)/2.5f);var p=c-Vector3.forward*Mathf.Lerp(3.3f,5.35f,local);Shot(p+new Vector3(8f,2.15f,.7f),p+Vector3.up*.92f,43f);return;}
            Shot(c+new Vector3(Mathf.Lerp(9.1f,7.1f,Ease((t-8f)/2.5f)),2f,0),c+Vector3.up*1.04f,45f);
        }
    }
}
