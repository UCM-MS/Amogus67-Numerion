#if UNITY_EDITOR
using System;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Actual Physics queries against isolated distant fixtures, not mocked hit arrays.</summary>
    public static class CameraCollisionValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Camera Collision")]
        public static void Run()
        {
            checks = 0; GameObject fixture = null;
            try
            {
                fixture = new GameObject("Numerion camera collision validation");
                fixture.transform.position = new Vector3(500, 500, 500);
                Vector3 pivot = fixture.transform.position;
                var owner = new GameObject("Owned player capsule"); owner.transform.SetParent(fixture.transform, false);
                var capsule = owner.AddComponent<CapsuleCollider>(); capsule.height = 1.8f; capsule.radius = .3f;
                capsule.center = Vector3.down * .45f; // the camera pivot starts inside the local capsule.
                var camera = new ExplorerCameraCollision();
                Physics.SyncTransforms();
                Vector3 unobstructed = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(Near(unobstructed, pivot + Vector3.forward * 6), "The owner's initial capsule overlap must not collapse the camera.");

                var wall = Box(fixture.transform, "Close wall", new Vector3(0, 0, .45f), new Vector3(5, 4, .1f));
                Physics.SyncTransforms();
                Vector3 close = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(close.z - pivot.z < .23f && close.z - pivot.z > .1f, "A close wall must pull the camera inside .75m rather than placing it through the wall.");
                Require(Vector3.Distance(close, wall.GetComponent<BoxCollider>().ClosestPoint(close)) >= ExplorerCameraCollision.Radius - .005f,
                    "The corrected camera sphere must have physical clearance from the close wall.");
                wall.transform.localPosition = new Vector3(0, 0, .261f); Physics.SyncTransforms();
                Vector3 almostTouching = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(Vector3.Distance(almostTouching, pivot) < .005f
                    && Vector3.Distance(almostTouching, wall.GetComponent<BoxCollider>().ClosestPoint(almostTouching)) >= ExplorerCameraCollision.Radius,
                    "A hit closer than the fallback minimum must still preserve real sphere clearance.");

                wall.transform.localPosition = new Vector3(0, 0, 3);
                var ownChild = Box(owner.transform, "Owned accessory collider before the wall", new Vector3(0, 0, 1), new Vector3(.4f, .4f, .1f));
                Physics.SyncTransforms();
                Vector3 filtered = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(filtered.z - pivot.z > 2.6f && filtered.z - pivot.z < 2.8f, "Skipping an owned first hit must still find the wall behind it.");
                ownChild.SetActive(false);
                wall.SetActive(false);
                var trigger = Box(fixture.transform, "Nonblocking trigger", new Vector3(0, 0, 1), Vector3.one);
                trigger.GetComponent<BoxCollider>().isTrigger = true;
                Physics.SyncTransforms();
                Vector3 triggerOnly = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(Near(triggerOnly, pivot + Vector3.forward * 6), "Interaction triggers must not obstruct the camera.");
                trigger.SetActive(false);

                Vector3 outward = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward, owner.transform, .016f);
                Require(outward.z > pivot.z + 1 && outward.z < pivot.z + 6, "Pull-out must ease outward after an obstruction clears.");
                for (int i = 0; i < 80; i++) outward = camera.Resolve(pivot, Vector3.forward * 6, outward, owner.transform, .016f);
                Require(Near(outward, pivot + Vector3.forward * 6, .001f), "Smoothed pull-out should converge to the requested distance.");

                wall.SetActive(true); wall.transform.localPosition = new Vector3(0, 0, .8f);
                Physics.SyncTransforms();
                Vector3 inward = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .001f);
                Require(inward.z - pivot.z < .56f, "Pull-in must happen immediately even at a tiny frame delta.");
                wall.SetActive(false);
                var corner = Box(fixture.transform, "Corner on the interpolated path", new Vector3(2.5f, 0, 2.5f), new Vector3(.4f, 4, .4f));
                Physics.SyncTransforms();
                float halfBlendDelta = Mathf.Log(2) / 12;
                Vector3 cornerResult = camera.Resolve(pivot, Vector3.forward * 5, pivot + Vector3.right * 5, owner.transform, halfBlendDelta);
                Require(Vector3.Distance(cornerResult, pivot) < 3.3f, "A final sweep must correct the smoothed camera when it crosses a corner.");
                corner.SetActive(false);

                wall.SetActive(true); wall.transform.localPosition = new Vector3(0, 0, -2);
                Physics.SyncTransforms();
                Vector3 opposite = camera.Resolve(pivot, Vector3.forward * 6, pivot - Vector3.forward * 6, owner.transform, .016f);
                Require(opposite.z < pivot.z - 1.6f && opposite.z > pivot.z - 1.8f,
                    "An opposite collinear interpolation ray must still sweep its own rear wall.");
                wall.SetActive(false);

                var overlap = Box(fixture.transform, "Obstruction initially overlapping the pivot", new Vector3(.1f, 0, 0), Vector3.one * .2f);
                Physics.SyncTransforms();
                Vector3 initial = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(Vector3.Distance(initial, pivot) <= ExplorerCameraCollision.MinimumDistance + .001f, "An external initial overlap must not let a sphere sweep tunnel out through the wall.");
                overlap.SetActive(false);

                var crowd = new GameObject("Saturated sweep owner geometry"); crowd.transform.SetParent(owner.transform, false);
                for (int i = 0; i < 270; i++)
                    Box(crowd.transform, "Owner collider " + i, new Vector3(0, 0, .6f + i * .01f), new Vector3(.1f, .1f, .005f));
                wall.SetActive(true); wall.transform.localPosition = new Vector3(0, 0, 4);
                Physics.SyncTransforms();
                Vector3 saturated = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(camera.LastQuerySaturated, "The fixture must exercise the actual fixed-buffer overflow branch.");
                Require(Vector3.Distance(saturated, pivot) <= ExplorerCameraCollision.MinimumDistance + .001f,
                    "An unsorted saturated hit set hidden by owner geometry must fail conservatively.");
                wall.transform.localPosition = new Vector3(0, 0, .5f); Physics.SyncTransforms();
                Vector3 saturatedExternal = camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 6, owner.transform, .016f);
                Require(camera.LastQuerySaturated && saturatedExternal.z > pivot.z + .15f && saturatedExternal.z < pivot.z + .3f,
                    "The independent nearest external hit must preserve a useful distance when the larger sweep buffer fills.");
                crowd.SetActive(false); wall.SetActive(false);
                Physics.SyncTransforms();
                Require(Near(camera.Resolve(pivot, Vector3.zero, pivot, owner.transform, .016f), pivot), "Zero offset should not produce a NaN camera.");
                Require(Near(camera.Resolve(pivot, new Vector3(float.NaN, 0, 0), pivot, owner.transform, .016f), pivot), "Invalid offsets must fail safely.");
                Require(Near(camera.Resolve(pivot, Vector3.one * float.MaxValue, pivot, owner.transform, .016f), pivot), "Finite components whose magnitude overflows must also fail safely.");
                Vector3 invalidCurrent = camera.Resolve(pivot, Vector3.forward * 6, new Vector3(float.NaN, 0, 0), owner.transform, .016f);
                Require(float.IsFinite(invalidCurrent.x) && float.IsFinite(invalidCurrent.y) && float.IsFinite(invalidCurrent.z), "Invalid previous positions must not poison the camera.");
                Require(Near(camera.Resolve(pivot, Vector3.forward * 6, pivot + Vector3.forward * 2, owner.transform, float.NaN), pivot + Vector3.forward * 2),
                    "An invalid frame delta must not produce NaN interpolation or movement.");
                Debug.Log("NUMERION_CAMERA_COLLISION_PASSED: " + checks + " actual physics checks; close walls, owned first hit, triggers, immediate pull-in/eased pull-out, corner sweep, initial overlaps, saturated unordered hit buffers and finite guards.");
            }
            finally { if (fixture) Object.DestroyImmediate(fixture); Physics.SyncTransforms(); }
        }
        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var item = new GameObject(name); item.transform.SetParent(parent, false); item.transform.localPosition = position;
            item.AddComponent<BoxCollider>().size = size; return item;
        }
        private static bool Near(Vector3 a, Vector3 b, float epsilon = .0001f) => (a - b).sqrMagnitude <= epsilon * epsilon;
        private static void Require(bool result, string message)
        { checks++; if (!result) throw new InvalidOperationException("Camera collision validation: " + message); }
    }
}
#endif
