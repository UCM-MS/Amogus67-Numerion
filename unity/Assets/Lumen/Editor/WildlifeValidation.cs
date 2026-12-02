#if UNITY_EDITOR
using System;
using Lumen.World;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    public static class WildlifeValidation
    {
        [MenuItem("Numerion/Validate Garden Wildlife")]
        public static void Run()
        {
            int checks=0;GameObject root=null;bool frozen=WorldAnimation.Frozen;
            void Require(bool value,string label){checks++;if(!value)throw new InvalidOperationException("Garden wildlife: "+label);}
            try
            {
                WorldAnimation.Frozen=false;root=new GameObject("Wildlife validation");
                var life=CampusWildlife.Attach(root.transform);
                Require(root.GetComponentsInChildren<Renderer>().Length<=CampusWildlife.MaximumRenderers,"Bounded renderer budget.");
                Require(root.GetComponentsInChildren<Light>().Length==0&&root.GetComponentsInChildren<Collider>().Length==0,"Decorations introduce neither lights nor collision.");
                int triangles=0;
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=filter.sharedMesh;triangles+=mesh.triangles.Length/3;
                    Require(mesh.isReadable&&mesh.vertexCount>0,"Original inspectable geometry.");
                    Require(mesh.vertices.Length==mesh.normals.Length,"Lighting normals are present.");
                }
                Require(triangles<3000,"Small standalone ecology geometry budget.");
                Require(life.BirdCount>=3&&life.BirdCount<=5&&life.ButterflyCount==6,"Bounded wildlife counts.");
                Vector3 first=life.BirdMesh.vertices[0];
                for(int frame=0;frame<240;frame++)
                {
                    life.Advance(1f/60,Vector3.zero);
                    foreach(var mesh in new[]{life.BirdMesh,life.ButterflyMesh})
                    {
                        var vertices=mesh.vertices;var normals=mesh.normals;
                        for(int i=0;i<vertices.Length;i++)
                        {
                            Vector3 p=vertices[i];
                            Require(float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z),"Animated vertices stay finite.");
                            Require(p.y>.2f&&p.y<8&&Mathf.Abs(p.x)<20&&Mathf.Abs(p.z)<20,"Wildlife stays in its visual flight area.");
                            Require(normals[i].sqrMagnitude>.8f,"Animated triangles keep usable normals.");
                        }
                    }
                }
                Require((life.BirdMesh.vertices[0]-first).sqrMagnitude>.1f,"Birds fly rather than remaining static props.");
                float phase=life.Phase;var at=life.BirdMesh.vertices;
                WorldAnimation.Frozen=true;life.Advance(.1f,Vector3.zero);
                Require(life.Phase==phase&&life.BirdMesh.vertices[0]==at[0],"Reduced motion/photo freeze preserves actual poses.");
                WorldAnimation.Frozen=false;
                life.Advance(float.NaN);life.Advance(float.PositiveInfinity);life.Advance(-1);
                Require(life.Phase==phase,"Invalid time cannot poison the clock.");
                life.Advance(.1f,Vector3.one*1000);
                foreach(var renderer in life.GetComponentsInChildren<MeshRenderer>())
                    if(renderer.gameObject.name=="Flying swallows"||renderer.gameObject.name=="Meadow butterflies")
                        Require(!renderer.enabled,"Distant animated meshes are culled.");
                life.Advance(.1f,Vector3.zero);
                Require(life.BirdMesh.vertices[0]!=at[0],"Animation resumes on returning to the garden.");
                Debug.Log("NUMERION_WILDLIFE_PASSED: "+checks+" actual mesh/motion checks; "+triangles+" triangles, bounded birds/butterflies, no lights/collision, freeze/invalid-time and distance-culling.");
            }
            finally{WorldAnimation.Frozen=frozen;if(root)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
