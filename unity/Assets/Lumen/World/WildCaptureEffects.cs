using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    /// <summary>A short local presentation for the field throw and its result.</summary>
    internal sealed class WildCaptureEffects : MonoBehaviour
    {
        private static readonly Color CapsuleCream = new Color(.98f, .87f, .62f);
        private static readonly Color CapsuleCyan = new Color(.29f, .89f, .77f);
        private static readonly Color CapsuleCoral = new Color(1f, .48f, .29f);
        private Transform capsule, lens, pulse;
        private MeshRenderer pulseRenderer;
        private Material successMaterial, missMaterial;
        private bool still;

        public static WildCaptureEffects Create(Transform stage, bool reducedMotion)
        {
            var root = new GameObject("Wild capture / capsule");
            root.transform.SetParent(stage, false);
            var effect = root.AddComponent<WildCaptureEffects>();
            effect.still = reducedMotion;
            effect.capsule = Piece(root.transform, PrimitiveType.Sphere, "Capsule shell",
                LumenMaterials.Get("field capsule / cream ceramic", CapsuleCream, .12f, .62f));
            effect.lens = Piece(effect.capsule, PrimitiveType.Cylinder, "Capsule jade belt",
                LumenMaterials.Get("field capsule / jade inlay", CapsuleCyan, .23f, .71f, .35f));
            effect.lens.localRotation = Quaternion.Euler(0, 0, 90);
            effect.lens.localScale = new Vector3(1.05f, .10f, 1.05f);
            effect.capsule.localScale = Vector3.one * .26f;
            effect.successMaterial = LumenMaterials.Get("field capsule / signal caught", CapsuleCyan, .04f, .55f, 1.2f);
            effect.missMaterial = LumenMaterials.Get("field capsule / signal missed", CapsuleCoral, .04f, .55f, .70f);
            effect.pulse = Piece(root.transform, PrimitiveType.Sphere, "Capsule impact sighting", effect.successMaterial);
            effect.pulseRenderer = effect.pulse.GetComponent<MeshRenderer>();
            effect.pulse.gameObject.SetActive(false);
            return effect;
        }

        public void Fly(Vector3 start, Vector3 target, float progress)
        {
            capsule.position = still ? target : Vector3.Lerp(start, target, progress)
                + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * .71f);
            capsule.rotation = still ? Quaternion.identity : Quaternion.Euler(progress * 500f, 20f, progress * 210f);
        }

        public void Impact(Vector3 target, bool caught, float progress)
        {
            capsule.gameObject.SetActive(false);
            pulse.gameObject.SetActive(true);
            pulseRenderer.sharedMaterial = caught ? successMaterial : missMaterial;
            pulse.position = target + Vector3.up * (still ? 0f : progress * .24f);
            float strength = still ? .17f : Mathf.Lerp(.44f, .03f, progress);
            pulse.localScale = new Vector3(strength, strength, strength);
        }

        private static Transform Piece(Transform parent, PrimitiveType shape, string name, Material finish)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            if (part.TryGetComponent<Collider>(out var collider))
            {
                collider.enabled = false;
                Destroy(collider);
            }
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }
    }
}
