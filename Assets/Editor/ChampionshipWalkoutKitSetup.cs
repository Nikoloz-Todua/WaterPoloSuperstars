using System;
using System.Collections.Generic;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace ToduStudios.WaterPolo.Editor
{
    /// <summary>Generate a separate fitted, skinned garment from each production bind surface.</summary>
    public static class ChampionshipWalkoutKitSetup
    {
        const string Folder="Assets/Resources/ChampionshipWalkoutKit";
        readonly struct Origin
        {
            internal readonly int a,b;
            internal readonly float t;
            public Origin(int a,int b,float t){this.a=a;this.b=b;this.t=t;}
        }
        [MenuItem("Tools/Water Polo/Arena/Build Championship Walkout Clothing (33B.2B)")]
        public static void Build()
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","ChampionshipWalkoutKit");
            var library=AthleteLibrary.Current;
            for(int i=0;i<library.Count;i++)
            {
                var entry=library.entries[i];if(!entry.ready&&i!=0)continue;
                var body=library.Resolve(i).GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s=>s.name=="AthleteBody");
                var mesh=BuildMesh(body,entry.id);
                string path=$"{Folder}/{entry.id}.asset";
                var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(saved==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(mesh);}
            }
            AssetDatabase.SaveAssets();
        }

        static Mesh BuildMesh(SkinnedMeshRenderer body,string id)
        {
            var source=body.sharedMesh;var weights=source.boneWeights;var bindposes=source.bindposes;
            var names=body.bones.Select(b=>b.name).ToArray();
            int Bone(string name)=>Array.IndexOf(names,name);
            Vector3 BonePoint(string name)=>bindposes[Bone(name)].inverse.GetColumn(3);
            float waist=BonePoint("pelvis").z+.045f,collar=BonePoint("neck_01").z+.042f;
            using var data=MeshUtility.AcquireReadOnlyMeshData(source);
            using var positions=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
            using var normals=new NativeArray<Vector3>(source.vertexCount,Allocator.Temp);
            data[0].GetVertices(positions);data[0].GetNormals(normals);
            var p=positions.ToArray();var n=normals.ToArray();
            float Influence(BoneWeight w,Func<string,bool> match)
            {
                float v=0;if(match(names[w.boneIndex0]))v+=w.weight0;if(match(names[w.boneIndex1]))v+=w.weight1;
                if(match(names[w.boneIndex2]))v+=w.weight2;if(match(names[w.boneIndex3]))v+=w.weight3;return v;
            }
            bool Torso(string name)=>name=="pelvis"||name.StartsWith("spine_")||name.StartsWith("clavicle_")||name=="neck_01";
            bool Arm(string name)=>name.StartsWith("upperarm_")||name.StartsWith("lowerarm_")||name.StartsWith("clavicle_");
            var mask=new float[p.Length];
            for(int i=0;i<p.Length;i++)
            {
                float torso=Mathf.Min(Mathf.Min(p[i].z-waist,collar-p[i].z),(.18f+Influence(weights[i],Torso)-.44f)*.22f);
                float sleeve=(Influence(weights[i],Arm)-.47f)*.19f;
                mask[i]=Mathf.Max(torso,sleeve);
            }
            var vertices=new List<Vector3>();var outNormals=new List<Vector3>();var uv=new List<Vector2>();var skin=new List<BoneWeight>();var origins=new List<Origin>();
            var jacket=new List<int>();var footwear=new List<int>();var remap=new Dictionary<int,int>();var edges=new Dictionary<(int,int),int>();
            int Add(int a,int b,float t)
            {
                Vector3 point=Vector3.Lerp(p[a],p[b],t),normal=Vector3.Lerp(n[a],n[b],t).normalized;
                int index=vertices.Count;vertices.Add(point+normal*.022f);outNormals.Add(normal);
                float wrap=Mathf.Atan2(point.x,-(point.y-.025f))/(2*Mathf.PI)+.5f;
                uv.Add(new Vector2(wrap,Mathf.InverseLerp(waist,collar,point.z)));
                skin.Add(a==b?weights[a]:Blend(weights[a],weights[b],t));origins.Add(new Origin(a,b,t));return index;
            }
            int Ensure(int i){if(!remap.TryGetValue(i,out int v)){v=Add(i,i,0f);remap.Add(i,v);}return v;}
            int Edge(int a,int b)
            {
                var key=a<b?(a,b):(b,a);if(edges.TryGetValue(key,out int v))return v;
                v=Add(a,b,mask[a]/(mask[a]-mask[b]));edges.Add(key,v);return v;
            }
            for(int sub=0;sub<data[0].subMeshCount;sub++)
            {
                using var indices=new NativeArray<int>(data[0].GetSubMesh(sub).indexCount,Allocator.Temp);
                data[0].GetIndices(indices,sub,true);
                var polygon=new List<int>(4);
                for(int i=0;i<indices.Length;i+=3)
                {
                    polygon.Clear();
                    for(int corner=0;corner<3;corner++)
                    {
                        int a=indices[i+corner],b=indices[i+(corner+1)%3];
                        if(mask[a]>=0)polygon.Add(Ensure(a));
                        if((mask[a]>=0)!=(mask[b]>=0))polygon.Add(Edge(a,b));
                    }
                    for(int k=1;k<polygon.Count-1;k++){jacket.Add(polygon[0]);jacket.Add(polygon[k]);jacket.Add(polygon[k+1]);}
                }
            }
            int jacketVertexCount=vertices.Count;
            foreach(string side in new[]{"l","r"})
            {
                int foot=Bone("foot_"+side),toe=Bone("ball_"+side);
                var point=BonePoint("foot_"+side);var toePoint=BonePoint("ball_"+side);
                var footVertices=p.Where(v=>v.z<.16f && Mathf.Sign(v.x)==Mathf.Sign(point.x)).ToArray();
                if(footVertices.Length<5)continue;
                float minX=footVertices.Min(v=>v.x),maxX=footVertices.Max(v=>v.x),minY=footVertices.Min(v=>v.y),maxY=footVertices.Max(v=>v.y),bottom=footVertices.Min(v=>v.z);
                float cx=(minX+maxX)*.5f,cy=(minY+maxY)*.5f,rx=(maxX-minX)*.5f+.009f,ry=(maxY-minY)*.5f+.012f;
                int ShoeVertex(Vector3 pos,Vector3 normal)
                {
                    float flex=Mathf.InverseLerp(toePoint.y+.035f,toePoint.y-.035f,pos.y);
                    int index=vertices.Count;vertices.Add(pos);outNormals.Add(normal);uv.Add(Vector2.zero);
                    skin.Add(new BoneWeight{boneIndex0=foot,weight0=1-flex,boneIndex1=toe,weight1=flex});return index;
                }
                void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 normal)
                {
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0)(b,c)=(c,b);
                    footwear.Add(ShoeVertex(a,normal));footwear.Add(ShoeVertex(b,normal));footwear.Add(ShoeVertex(c,normal));
                }
                void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal){Tri(a,b,c,normal);Tri(a,c,d,normal);}
                float sole=bottom+.003f,top=sole+.025f;
                Vector3 Ring(float angle,float z)=>new(cx+rx*Mathf.Cos(angle),cy+ry*Mathf.Sin(angle),z);
                for(int i=0;i<20;i++)
                {
                    float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;
                    Tri(new Vector3(cx,cy,top),Ring(a,top),Ring(b,top),Vector3.forward);
                    Tri(new Vector3(cx,cy,sole),Ring(b,sole),Ring(a,sole),Vector3.back);
                    Quad(Ring(a,sole),Ring(b,sole),Ring(b,top),Ring(a,top),new Vector3(Mathf.Cos((a+b)*.5f),Mathf.Sin((a+b)*.5f),0));
                }
                float strapY=Mathf.Lerp(minY,maxY,.43f),strapWidth=(maxY-minY)*.34f;
                float arch=footVertices.Where(v=>Mathf.Abs(v.y-strapY)<strapWidth*.5f+.018f).Select(v=>v.z).DefaultIfEmpty(top+.045f).Max()+.012f;
                Vector3 Strap(float angle,float y)=>new(cx+rx*Mathf.Cos(angle),y,top+(arch-top)*Mathf.Sin(angle));
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                    Quad(Strap(a,strapY-strapWidth*.5f),Strap(b,strapY-strapWidth*.5f),Strap(b,strapY+strapWidth*.5f),Strap(a,strapY+strapWidth*.5f),new Vector3(Mathf.Cos((a+b)*.5f),0,Mathf.Sin((a+b)*.5f)));
                }
            }
            var mesh=new Mesh{name=id+" Championship jacket and slides"};
            mesh.SetVertices(vertices);mesh.SetNormals(outNormals);mesh.SetUVs(0,uv);mesh.boneWeights=skin.ToArray();mesh.bindposes=bindposes;
            mesh.subMeshCount=2;mesh.SetTriangles(jacket,0);mesh.SetTriangles(footwear,1);mesh.RecalculateBounds();
            // Copy only the active garment-region shape deltas. The evaluated production body still owns the pose.
            var deltas=new Vector3[p.Length];var garmentDeltas=new Vector3[vertices.Count];
            for(int shape=0;shape<source.blendShapeCount;shape++)
            for(int f=0;f<source.GetBlendShapeFrameCount(shape);f++)
            {
                source.GetBlendShapeFrameVertices(shape,f,deltas,null,null);bool any=false;
                for(int i=0;i<jacketVertexCount;i++)
                {
                    var from=origins[i];var delta=Vector3.Lerp(deltas[from.a],deltas[from.b],from.t);garmentDeltas[i]=delta;any|=delta.sqrMagnitude>1e-10f;
                }
                if(any)mesh.AddBlendShapeFrame(source.GetBlendShapeName(shape),source.GetBlendShapeFrameWeight(shape,f),garmentDeltas,null,null);
            }
            mesh.RecalculateTangents();return mesh;
        }
        static BoneWeight Blend(BoneWeight a,BoneWeight b,float t)
        {
            var weights=new Dictionary<int,float>();
            void Add(int bone,float w){weights.TryGetValue(bone,out float current);weights[bone]=current+w;}
            void Mix(BoneWeight w,float amount){Add(w.boneIndex0,w.weight0*amount);Add(w.boneIndex1,w.weight1*amount);Add(w.boneIndex2,w.weight2*amount);Add(w.boneIndex3,w.weight3*amount);}
            Mix(a,1-t);Mix(b,t);var top=weights.OrderByDescending(x=>x.Value).Take(4).ToArray();float sum=top.Sum(x=>x.Value);
            var result=new BoneWeight();
            if(top.Length>0){result.boneIndex0=top[0].Key;result.weight0=top[0].Value/sum;}
            if(top.Length>1){result.boneIndex1=top[1].Key;result.weight1=top[1].Value/sum;}
            if(top.Length>2){result.boneIndex2=top[2].Key;result.weight2=top[2].Value/sum;}
            if(top.Length>3){result.boneIndex3=top[3].Key;result.weight3=top[3].Value/sum;}
            return result;
        }
    }
}
