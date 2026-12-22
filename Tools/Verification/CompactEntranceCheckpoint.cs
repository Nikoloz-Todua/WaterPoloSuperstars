using System.IO;
using UnityEngine;
using UnityEditor;
using ToduStudios.WaterPolo.WaterVisuals;
public static class CompactEntranceCheckpoint
{
    public static string Run()
    {
        var entrance=Object.FindAnyObjectByType<VenueIntroductionAnchors>().championshipEntrance;
        var main=Camera.main;
        var obj=new GameObject("Checkpoint evidence camera");
        var camera=obj.AddComponent<Camera>();camera.CopyFrom(main);camera.enabled=false;
        var target=RenderTexture.GetTemporary(1280,720,24);var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        try
        {
            camera.targetTexture=target;camera.aspect=16f/9f;camera.nearClipPlane=.06f;camera.fieldOfView=40f;
            void Capture(string name,Vector3 eye,Vector3 look,bool top=false)
            {
                camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye,top?Vector3.forward:Vector3.up));
                camera.orthographic=top;camera.orthographicSize=40f;camera.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("docs/Evidence/Milestone33B2B/"+name+".png",image.EncodeToPNG());
            }
            var p=entrance.position;
            Capture("Entrance-Front",p+new Vector3(0,2.2f,10.5f),p+Vector3.up*2f);
            Capture("Entrance-ThreeQuarter",p+new Vector3(-5.4f,2.3f,8.4f),p+Vector3.up*2f);
            Capture("Entrance-Depth",p+new Vector3(1.2f,1.7f,3.4f),p+new Vector3(0,1.8f,-1.2f));
            Capture("Arena-Location",new Vector3(0,22,0),Vector3.zero,true);
        }
        finally{RenderTexture.active=old;camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(obj);Object.DestroyImmediate(image);}
        return entrance.position.ToString();
    }
}

