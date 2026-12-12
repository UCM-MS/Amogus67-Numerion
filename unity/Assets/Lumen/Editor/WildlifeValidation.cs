#if UNITY_EDITOR
using System;
using System.Linq;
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
            int checks=0;GameObject root=null, comparisonRoot=null;bool frozen=WorldAnimation.Frozen;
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
                var markings = life.transform.Find("Wildlife wing and beak markings").GetComponent<MeshFilter>().sharedMesh;
                Mesh[] animated={life.BirdMesh,life.ButterflyMesh,markings};
                var previous=new[]{life.BirdMesh.vertices[0],life.ButterflyMesh.vertices[0],markings.vertices[0]};
                for(int frame=0;frame<16;frame++)
                {
                    life.Advance(1f/120,Vector3.zero);
                    for(int meshIndex=0;meshIndex<animated.Length;meshIndex++)
                    {
                        Vector3 pose=animated[meshIndex].vertices[0];
                        Require((pose-previous[meshIndex]).sqrMagnitude>1e-8f,"Every wildlife mesh advances on each visible 120 Hz frame.");
                        previous[meshIndex]=pose;
                    }
                }
                Vector3 first=life.BirdMesh.vertices[0];
                for(int frame=0;frame<240;frame++)
                {
                    life.Advance(1f/60,Vector3.zero);
                    foreach(var mesh in animated)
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
                life.Advance(.45f, Vector3.zero);
                Require(Mathf.Abs(life.Phase - phase - .45f) < .0001f, "A slow frame does not discard elapsed flight time.");

                comparisonRoot = new GameObject("Wildlife cadence comparison");
                var reference = CampusWildlife.Attach(comparisonRoot.transform);
                reference.Advance(life.Phase, Vector3.zero);
                for (int frame = 0; frame < 30; frame++) life.Advance(1f / 30, Vector3.zero);
                for (int frame = 0; frame < 120; frame++) reference.Advance(1f / 120, Vector3.zero);
                Require(PosesNear(life.BirdMesh.vertices, reference.BirdMesh.vertices, .0002f)
                    && PosesNear(life.ButterflyMesh.vertices, reference.ButterflyMesh.vertices, .0002f),
                    "Equal time at 30 and 120 Hz gives the same complete flock and wing poses.");

                life.Advance((float)(CampusWildlife.FlightCycleSeconds - life.Phase - .005), Vector3.zero);
                var birdSeam = life.BirdMesh.vertices;
                var butterflySeam = life.ButterflyMesh.vertices;
                life.Advance(.01f, Vector3.zero);
                Require(life.Phase < .02f && PosesNear(birdSeam, life.BirdMesh.vertices, .35f)
                    && PosesNear(butterflySeam, life.ButterflyMesh.vertices, .35f), "The repeating flight cycle has no pose jump at its seam.");

                life.Advance(.1f,Vector3.one*1000);
                foreach(var renderer in life.GetComponentsInChildren<MeshRenderer>())
                    if (Array.IndexOf(animated, renderer.GetComponent<MeshFilter>().sharedMesh) >= 0)
                        Require(!renderer.enabled,"Distant animated meshes and their markings are culled.");
                life.Advance(.1f,Vector3.zero);
                Require(life.BirdMesh.vertices[0]!=at[0],"Animation resumes on returning to the garden.");
                CheckDistrictFlight(comparisonRoot.transform, Require);
                Debug.Log("NUMERION_WILDLIFE_PASSED: "+checks+" actual mesh/motion checks; "+triangles+" triangles, 30/120 Hz pose equivalence, continuous cycle, freeze and distance culling.");
            }
            finally
            {
                WorldAnimation.Frozen = frozen;
                if (comparisonRoot) UnityEngine.Object.DestroyImmediate(comparisonRoot);
                if (root) UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CheckDistrictFlight(Transform parent, Action<bool, string> require)
        {
            var life = CampusWildlife.Attach(parent, includeDistricts: true);
            var renderers = life.GetComponentsInChildren<MeshRenderer>()
                .Where(renderer => renderer.name.StartsWith("District ", StringComparison.Ordinal)).ToArray();
            var regions = renderers.GroupBy(renderer => renderer.transform.position).ToArray();
            int districtCount = AcademyWorld.SectionPositions.Length + AcademyWorld.ExpeditionCenters.Length + 1;
            require(regions.Length == districtCount && regions.All(region => region.Count() == 2),
                "Every school, expedition and companion island gets its own two wildlife batches.");
            require(!life.GetComponentInChildren<Collider>() && !life.GetComponentInChildren<Light>(),
                "District wildlife leaves paths and lighting budgets clear.");

            foreach (var region in regions)
            {
                life.Advance(.10f, region.Key);
                foreach (var renderer in region)
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var initial = mesh.vertices;
                    require(renderer.enabled && mesh.triangles.Length / 3 < 160 &&
                        initial.All(point => mesh.bounds.Contains(point)),
                        "Nearby wildlife fits its mesh budget and culling volume.");
                    require(mesh.normals.All(normal => normal.sqrMagnitude > .8f),
                        "All reserved district mesh indices have real faces and normals.");
                    life.Advance(1f / 120f, region.Key);
                    require(!PosesNear(initial, mesh.vertices, .0001f),
                        "District wildlife moves on every visible 120 Hz frame.");
                    var latest = mesh.vertices;
                    WorldAnimation.Frozen = true;
                    life.Advance(.10f, Vector3.one * 1000);
                    require(!renderer.enabled && PosesNear(latest, mesh.vertices, 0),
                        "Distant district culls during reduced motion and preserves its current pose.");
                    WorldAnimation.Frozen = false;
                    life.Advance(.10f, region.Key);
                }
            }
        }

        private static bool PosesNear(Vector3[] left, Vector3[] right, float distance)
        {
            if (left.Length != right.Length) return false;
            float limit = distance * distance;
            for (int i = 0; i < left.Length; i++)
                if ((left[i] - right[i]).sqrMagnitude > limit) return false;
            return true;
        }
    }
}
#endif
