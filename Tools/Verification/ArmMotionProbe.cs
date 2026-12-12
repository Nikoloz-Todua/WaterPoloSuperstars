using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class ArmMotionProbe
{
    const string Dir="docs/Evidence/Milestone33A7A1/";
    static Button Button(string name)=>Object.FindObjectsByType<Button>().Single(b=>b.name==name);
    static async Task Until(Func<bool> test)
    {
        float end=Time.realtimeSinceStartup+20;
        while(!test() && Time.realtimeSinceStartup<end) await Awaitable.NextFrameAsync();
        if(!test()) throw new TimeoutException();
    }

    public static Task<string> Before()=>Run("Before");
    public static Task<string> After()=>Run("After");

    static async Task<string> Run(string label)
    {
        await Until(()=>Object.FindAnyObjectByType<HubView>()?.Page == "Lobby");
        var hub=Object.FindAnyObjectByType<HubView>();
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        await Awaitable.NextFrameAsync();
        Button("OpenPracticePool").onClick.Invoke();
        await Until(()=>Object.FindObjectsByType<Button>().Any(b=>b.name=="PracticeMode"));
        Button("PracticeMode").onClick.Invoke();
        var player=Object.FindAnyObjectByType<PlayerSelection>().ActivePlayer;
        var ball=player.Interaction.Ball;
        ball.ResetForRestart(player.Motor.Position+player.Motor.Facing*.4f);
        if(!player.Interaction.TryCollect()) throw new InvalidOperationException("Pickup failed");
        await Until(()=>!ball.IsGathering && player.Interaction.HasBall);
        var rig=player.GetComponentInChildren<RiggedSwimmerVisual>();
        var animator=rig.GetComponent<Animator>();
        var skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(b=>b.name=="AthleteBody");
        var humerus=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var elbow=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var wrist=animator.GetBoneTransform(HumanBodyBones.RightHand);
        var chest=animator.GetBoneTransform(HumanBodyBones.Chest);
        var baked=new Mesh();
        var verts=new List<Vector3>();
        skin.BakeMesh(baked);
        baked.GetVertices(verts);
        Vector3 mid=(humerus.position+elbow.position)*.5f;
        int vertex=Enumerable.Range(0,verts.Count).OrderBy(i=>Vector3.Distance(mid,skin.transform.TransformPoint(verts[i]))).First();
        var fit=Enumerable.Range(0,skin.sharedMesh.blendShapeCount).Where(i=>skin.sharedMesh.GetBlendShapeName(i).Contains("RightUpperArm")).ToArray();
        int oldRate=Application.targetFrameRate, sync=QualitySettings.vSyncCount;
        var rows=new List<string>{"scenario,rate,frame,dt,upper_deg,elbow_step_m,wrist_step_m,vertex_step_m,shape_step_pct,anchor_gap_m,minimum_digit_gap_m,owner"};
        var digits=new List<int>();
        var bones=skin.bones;
        var influences=skin.sharedMesh.GetAllBoneWeights();
        var counts=skin.sharedMesh.GetBonesPerVertex();
        int offset=0;
        for(int i=0;i<counts.Length;i++){
            var bone=bones[influences[offset].boneIndex];
            if(bone.IsChildOf(wrist) && bone!=wrist) digits.Add(i);
            offset+=counts[i];
        }
        var charge=player.GetComponent<ShotCharge>();
        var combat=player.GetComponent<SwimmerCombatActions>();
        var camera=new GameObject("Arm motion evidence").AddComponent<Camera>();
        var target=new RenderTexture(240,200,24);
        camera.CopyFrom(Camera.main);
        camera.enabled=false;
        camera.targetTexture=target;
        camera.orthographic=true;
        camera.orthographicSize=.39f;
        camera.aspect=1.2f;
        camera.cullingMask &= ~(1<<5);
        var sheet=new Texture2D(240*8,200*4,TextureFormat.RGB24,false);
        try {
            QualitySettings.vSyncCount=0;
            foreach(int rate in new[]{30,60,-1}){
                Application.targetFrameRate=rate;
                foreach(string scenario in new[]{"hold","turn","charge","fake"}){
                if(scenario=="charge" && !charge.BeginCharge()) throw new InvalidOperationException("Charge refused");
                if(scenario=="fake" && !combat.BeginFake(camera)) throw new InvalidOperationException("Fake refused");
                Quaternion prior=Quaternion.identity;
                Vector3 e=default,w=default,v=default;
                float[] priorWeights=new float[fit.Length];
                for(int i=0;i<101;i++){
                    if(scenario=="turn") player.Motor.SetFacingDirection(Quaternion.AngleAxis(i*1.2f,Vector3.up)*Vector3.forward);
                    await Awaitable.NextFrameAsync();
                    await Awaitable.EndOfFrameAsync();
                    skin.BakeMesh(baked);
                    baked.GetVertices(verts);
                    var rotation=Quaternion.Inverse(chest.rotation)*humerus.rotation;
                    var ep=chest.InverseTransformPoint(elbow.position);
                    var wp=chest.InverseTransformPoint(wrist.position);
                    var vp=chest.InverseTransformPoint(skin.transform.TransformPoint(verts[vertex]));
                    float correction=0;
                    for(int k=0;k<fit.Length;k++){
                        float now=skin.GetBlendShapeWeight(fit[k]);
                        correction=Mathf.Max(correction,Mathf.Abs(now-priorWeights[k]));
                        priorWeights[k]=now;
                    }
                    float gap=Vector3.Distance(rig.EvaluatedPalm,ball.transform.position)-ball.Radius;
                    float closest=float.PositiveInfinity;
                    foreach(var d in digits) closest=Mathf.Min(closest,Vector3.Distance(skin.transform.TransformPoint(verts[d]),ball.transform.position)-ball.Radius);
                    if(i>0) rows.Add(FormattableString.Invariant($"{scenario},{rate},{Time.frameCount},{Time.unscaledDeltaTime:R},{Quaternion.Angle(prior,rotation):F5},{(e-ep).magnitude:F6},{(w-wp).magnitude:F6},{(v-vp).magnitude:F6},{correction:F5},{gap:F6},{closest:F6},{player.Interaction.HasBall}"));
                    if(rate==60 && i>=30 && i<38){
                        Vector3 center=(humerus.position+ball.transform.position)*.5f;
                        Vector3 view=(player.transform.right+player.transform.forward*.38f+Vector3.up*.25f).normalized;
                        camera.transform.SetPositionAndRotation(center+view*2,Quaternion.LookRotation(-view));
                        camera.Render();
                        var priorTarget=RenderTexture.active;
                        RenderTexture.active=target;
                        sheet.ReadPixels(new Rect(0,0,240,200),(i-30)*240,Array.IndexOf(new[]{"fake","charge","turn","hold"},scenario)*200,false);
                        RenderTexture.active=priorTarget;
                    }
                    prior=rotation;e=ep;w=wp;v=vp;
                }
                if(scenario=="charge") charge.CancelCharge();
                if(scenario=="fake") combat.EndFake(camera,true);
                player.Motor.ClearFacingDirection();
                }
            }
            File.WriteAllLines(Dir+label+"-practice-hold.csv",rows);
            File.WriteAllBytes(Dir+label+"-practice-arm.jpg",sheet.EncodeToJPG(92));
        }finally{
            Object.Destroy(baked);
            Object.Destroy(sheet);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
            Application.targetFrameRate=oldRate;
            QualitySettings.vSyncCount=sync;
            Button("ExitPractice").onClick.Invoke();
        }
        return "Sampled 1,200 frame intervals across four practice actions and three pacing settings.";
    }
}
