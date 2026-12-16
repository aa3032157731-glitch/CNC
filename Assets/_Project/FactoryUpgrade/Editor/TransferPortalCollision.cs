using System.Collections.Generic;
using CNC.DigitalTwin;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>在单独的碰撞几何中切出可通行门洞。</summary>
    internal static class TransferPortalCollision
    {
        // 保持原始模型与可见建筑不变
        const string MeshPath = FactoryUpgradeSharedKit.UpgradeMeshDir + "/IndustrialDetails/Hall1_Open007.asset";

        public static void OpenBay()
        {
            var collider=GameObject.Find("Building_Collider").GetComponent<MeshCollider>();
            var original=collider.sharedMesh;
            if (AssetDatabase.GetAssetPath(original)==MeshPath) return;
            if (collider.convex || !original) throw new System.InvalidOperationException("Expected the static hall mesh.");
            var tr=collider.transform;
            var vertices=original.vertices;
            var indices=original.triangles;
            var opening=new Bounds();
            opening.SetMinMax(new Vector3(50.43f,.95f,314.3f),new Vector3(68.11f,10.7f,316.15f));
            var points=new List<Vector3>(vertices);
            var faces=new List<int>(indices.Length);
            var poly=new List<Vector3>(10);
            var outside=new List<Vector3>(10);
            var inside=new List<Vector3>(10);
            for (int i=0;i<indices.Length;i+=3)
            {
                var a=tr.TransformPoint(vertices[indices[i]]);
                var b=tr.TransformPoint(vertices[indices[i+1]]);
                var c=tr.TransformPoint(vertices[indices[i+2]]);
                var bounds=new Bounds(a,Vector3.zero);
                bounds.Encapsulate(b);bounds.Encapsulate(c);
                if(!opening.Intersects(bounds))
                {
                    faces.Add(indices[i]);faces.Add(indices[i+1]);faces.Add(indices[i+2]);
                    continue;
                }
                // 按六个半空间逐面裁切，保留洞口外的区域
                poly.Clear();poly.Add(a);poly.Add(b);poly.Add(c);
                for(int j=0;j<6 && poly.Count>=3;j++)
                {
                    int axis=j/2;
                    float sign=j%2==0?1:-1;
                    float limit=sign>0?opening.min[axis]:opening.max[axis];
                    inside.Clear();outside.Clear();
                    Vector3 prev=poly[poly.Count-1];
                    float last=(prev[axis]-limit)*sign;
                    foreach(var v in poly)
                    {
                        float cur=(v[axis]-limit)*sign;
                        if((cur<0)!=(last<0))
                        {
                            var hit=Vector3.LerpUnclamped(prev,v,last/(last-cur));
                            outside.Add(hit);inside.Add(hit);
                        }
                        (cur<0?outside:inside).Add(v);
                        prev=v;last=cur;
                    }
                    if(outside.Count>=3)
                    {
                        int first=points.Count;
                        foreach(var p in outside) points.Add(tr.InverseTransformPoint(p));
                        for(int n=2;n<outside.Count;n++)
                        {
                            if(Vector3.Cross(outside[n-1]-outside[0],outside[n]-outside[0]).sqrMagnitude<1e-10f) continue;
                            faces.Add(first);faces.Add(first+n-1);faces.Add(first+n);
                        }
                    }
                    var swap=poly;poly=inside;inside=swap;
                }
            }
            var mesh=new Mesh { name="Hall1_Open007",indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16 };
            mesh.SetVertices(points);mesh.SetTriangles(faces,0);
            collider.sharedMesh=FactoryUpgradeSharedKit.SaveMeshAsset("IndustrialDetails","Hall1_Open007",mesh);
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            EditorUtility.SetDirty(collider);
        }

        public static void Verify()
        {
            Physics.SyncTransforms();
            foreach(var lane in new[]{new Vector2(54.8f,50.6f),new Vector2(62.4f,60.3f)})
                for(int i=0;i<=80;i++)
                {
                    float z=312f+i*.5f;
                    float x=Mathf.Lerp(lane.x,lane.y,Mathf.InverseLerp(TransferPassage.StartZ,TransferPassage.EndZ,z));
                    var p=new Vector3(x,TransferPassage.Height(z),z);
                    if(!Physics.Raycast(p+Vector3.up*.22f,Vector3.down,out var hit,.44f,1,QueryTriggerInteraction.Ignore) ||
                       Mathf.Abs(hit.point.y-p.y)>.09f ||
                       Physics.CheckCapsule(p+Vector3.up*.62f,p+Vector3.up*1.5f,.49f,1,QueryTriggerInteraction.Ignore))
                        throw new System.InvalidOperationException("Transfer lane obstructed or unsupported at "+p);
                }
            if(!Physics.Raycast(new Vector3(45,3,312),Vector3.forward,5,1,QueryTriggerInteraction.Ignore))
                throw new System.InvalidOperationException("Adjacent hall wall lost its collider.");
        }
    }
}
