using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using ToduStudios.WaterPolo.WaterVisuals;
using Object=UnityEngine.Object;
public static class ChampionshipArena33B2GeometryAudit
{
public static object Run()
{
var root=GameObject.Find("Championship Spectator Bowl 33B2");
var all=Object.FindObjectsByType<VenueSeatingSection>(FindObjectsInactive.Include);
var current=root.GetComponentsInChildren<VenueSeatingSection>();
var names=new[]{"Pale aggregate","Satin navy balcony fascia","Satin cobalt portal frames","Acoustic Midnight Panels","Brushed Marine Alloy","Competition Polymer","Frosted Architectural LEDs","Professional light blue deck","Backstage archway print","Lower ribbon segmented change","Upper ribbon soft renewal"};
var materials=Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null&&names.Contains(m.name)).Distinct().Select(m=>$"{m.name}: {AssetDatabase.GetAssetPath(m)}").ToArray();
var results=new List<string>();
Vector3[] Poly(float x,float z,float c)=>new[]{new Vector3(-x,0,-z+c),new Vector3(-x,0,z-c),new Vector3(-x+c,0,z),new Vector3(x-c,0,z),new Vector3(x,0,z-c),new Vector3(x,0,-z+c),new Vector3(x-c,0,-z),new Vector3(-x+c,0,-z)};
for(int tier=0;tier<2;tier++){
var group=root.transform.GetChild(tier);
float x=tier==0?23:34,z=tier==0?37:48,c=tier==0?8:10,y=tier==0?2.05f:8.55f,rise=tier==0?.39f:.43f;
for(int side=0;side<8;side++){
var mesh=group.GetChild(side).GetComponentsInChildren<MeshFilter>().Single(f=>f.sharedMesh.name.EndsWith("Pale aggregate"));
var vs=mesh.sharedMesh.vertices;var ts=mesh.sharedMesh.triangles;
int hits=0,tests=0;
for(int row=0;row<12;row++){
float d=row*.83f;var points=Poly(x+d,z+d,c+.5857864f*d);
foreach(float ratio in new[]{.003f,.015f,.985f,.997f}){
var p=Vector3.Lerp(points[side],points[(side+1)%8],ratio)+Vector3.up*(y+row*rise);
tests++;
for(int i=0;i<ts.Length;i+=3){
var a=vs[ts[i]];var b=vs[ts[i+1]];var v=vs[ts[i+2]];
if(Mathf.Abs(a.y-p.y)>.035f||Mathf.Abs(b.y-p.y)>.035f||Mathf.Abs(v.y-p.y)>.035f)continue;
float Cross(Vector3 q,Vector3 r)=>q.x*r.z-q.z*r.x;
float determinant=Cross(b-a,v-a);
if(Mathf.Abs(determinant)<.00001f)continue;
float u=Cross(p-a,v-a)/determinant;float w=Cross(b-a,p-a)/determinant;
if(u>=-.0001f&&w>=-.0001f&&u+w<=1.0001f){hits++;break;}
}
}
}
results.Add($"tier {tier+1} side {side+1}, connected edge floor samples {hits}/{tests}");
}
}
var crowd=Object.FindAnyObjectByType<ChampionshipCrowd>();
var report=new{retiredSeatCapacity=all.Except(current).Sum(s=>s.SeatCount),afterSeats=current.Sum(s=>s.SeatCount),markers=current.Length,sectors=crowd.SectorCount,architectureRenderers=root.GetComponentsInChildren<Renderer>().Length,architectureColliders=root.GetComponentsInChildren<Collider>().Length,materials,results};
Directory.CreateDirectory("Temp/33B2");
File.WriteAllText("Temp/33B2/geometry-audit.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return report;
}
}

