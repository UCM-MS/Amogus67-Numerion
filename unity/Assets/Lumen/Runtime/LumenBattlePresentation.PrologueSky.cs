using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private Transform prologueSkyOrbit;
        private float prologueSkyTime;

        private void BuildPrologueSky()
        {
            var silhouettes = new CampusMeshDraft();
            // The widest ruins sit outside the gate. Thin rooftop profiles break the otherwise flat horizon.
            for (int i = 0; i < 4; i++)
            {
                float x = 3.15f + i * .83f;
                float height = .38f + .14f * Mathf.Sin(1.72f * i + .42f);
                AddPrologueObservatory(silhouettes, x, height, i % 2 == 0, -6.45f);
                AddPrologueObservatory(silhouettes, -x - .2f, height * .71f, i % 2 != 0, -6.69f);
            }

            var clouds = new CampusMeshDraft();
            AddSkyRibbon(clouds, new Vector3(0, .89f, -7.38f), 5.25f, .10f, .09f, .7f);
            AddSkyRibbon(clouds, new Vector3(.21f, 1.21f, -7.52f), 5.9f, .064f, .045f, 1.9f);

            Vector3 moonPosition = new Vector3(-2.62f, 1.86f, -5.93f);
            var constellation = new CampusMeshDraft();
            BuildCrescent(constellation, moonPosition, .56f, .51f, .28f, -.23f);
            StarDiamond(constellation, moonPosition + new Vector3(-.71f, .24f, .02f), .065f, .092f);
            StarDiamond(constellation, moonPosition + new Vector3(.69f, .08f, -.01f), .032f, .052f);
            StarDiamond(constellation, new Vector3(1.64f, 1.62f, -6.46f), .049f, .075f);
            for (int i = 0; i < 15; i++)
            {
                float x = Mathf.Lerp(-5.9f, 5.9f, (i + .5f) / 15);
                float y = 1.49f + Mathf.Repeat(i * .618034f, 1f) * .91f;
                float size = i % 4 == 0 ? .033f : .018f;
                StarDiamond(constellation, new Vector3(x, y, -7.18f), size, size * 1.27f);
            }

            var orbit = new CampusMeshDraft();
            // The orbit's origin is local to the moon. A small inclination change reads as celestial motion.
            AddSkyRibbon(orbit, new Vector3(.08f, -.27f, -.045f), 1.52f, .19f, .014f, .4f);
            AddSkyRibbon(orbit, new Vector3(.12f, -.36f, -.051f), 1.27f, .12f, .011f, .65f);
            StarDiamond(orbit, new Vector3(.88f, -.25f, -.035f), .036f, .052f);

            AddPrologueSkyMesh("Ridge observatories", silhouettes,
                LumenMaterials.Get("prologue/sky/observatories", new Color(.14f, .085f, .24f), 0, .32f, .20f));
            AddPrologueSkyMesh("Twilight haze", clouds,
                LumenMaterials.Get("prologue/sky/haze", new Color(.31f, .20f, .44f), 0, .45f, .42f));
            AddPrologueSkyMesh("Crescent and constellation", constellation,
                LumenMaterials.Get("prologue/sky/crescent", new Color(.66f, .75f, .94f), .04f, .53f, .8f));
            prologueSkyOrbit = AddPrologueSkyMesh("Crescent orbital traces", orbit,
                LumenMaterials.Get("prologue/sky/orbit", new Color(.60f, .44f, .71f), .06f, .43f, .66f));
            prologueSkyOrbit.localPosition = moonPosition;
            prologueSkyOrbit.localRotation = Quaternion.Euler(0, 0, 11f);
        }

        private Transform AddPrologueSkyMesh(string title, CampusMeshDraft draft, Material material)
        {
            Transform mesh = MeshObject(title, draft, material);
            var renderer = mesh.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return mesh;
        }

        private static void AddPrologueObservatory(CampusMeshDraft draft, float x, float height, bool dome, float z)
        {
            const float floor = .32f;
            draft.Box(new Vector3(x, floor + height * .5f, z), new Vector3(.24f, height, .19f));
            float cap = floor + height;
            draft.Box(new Vector3(x, cap, z), new Vector3(.32f, .042f, .23f));
            if (dome)
            {
                Vector3 center = new Vector3(x, cap + .018f, z + .03f);
                for (int segment = 0; segment < 8; segment++)
                {
                    float a = segment * Mathf.PI / 8, b = (segment + 1) * Mathf.PI / 8;
                    draft.Triangle(center, center + new Vector3(Mathf.Cos(a) * .145f, Mathf.Sin(a) * .101f, 0),
                        center + new Vector3(Mathf.Cos(b) * .145f, Mathf.Sin(b) * .101f, 0));
                }
            }
            else
            {
                draft.Box(new Vector3(x - .092f, cap + .053f, z), new Vector3(.057f, .115f, .067f));
                draft.Box(new Vector3(x + .092f, cap + .053f, z), new Vector3(.057f, .115f, .067f));
                draft.Box(new Vector3(x, cap + .10f, z - .014f), new Vector3(.022f, .16f, .028f));
            }
        }

        private static void AddSkyRibbon(CampusMeshDraft draft, Vector3 center, float radius, float rise, float width, float phase)
        {
            const int segments = 19;
            for (int i = 0; i < segments; i++)
            {
                float a = (float)i / segments, b = (i + 1f) / segments;
                Vector3 from = SkyRibbonPoint(center, radius, rise, phase, a);
                Vector3 to = SkyRibbonPoint(center, radius, rise, phase, b);
                float wa = width * (.14f + .86f * Mathf.Sin(Mathf.PI * a));
                float wb = width * (.14f + .86f * Mathf.Sin(Mathf.PI * b));
                draft.Quad(from - Vector3.up * wa, to - Vector3.up * wb, to + Vector3.up * wb, from + Vector3.up * wa);
            }
        }

        private static Vector3 SkyRibbonPoint(Vector3 center, float radius, float rise, float phase, float t) =>
            center + new Vector3(Mathf.Lerp(-radius, radius, t),
                Mathf.Sin(phase + t * Mathf.PI * 1.55f) * rise, 0);

        private static void BuildCrescent(CampusMeshDraft draft, Vector3 center, float radius, float cutRadius, float offset, float tilt)
        {
            // Two intersecting arcs form a single silhouette with clean points and no occluding decal.
            float outerAngle = Mathf.Acos((radius * radius + offset * offset - cutRadius * cutRadius) / (2 * radius * offset));
            float innerAngle = Mathf.Acos((radius * radius - offset * offset - cutRadius * cutRadius) / (2 * cutRadius * offset));
            Vector3 cutCenter = center + SkyArc(offset, tilt);
            const int segments = 26;
            for (int i = 0; i < segments; i++)
            {
                float from = (float)i / segments, to = (i + 1f) / segments;
                Vector3 outerFrom = center + SkyArc(radius, tilt + Mathf.Lerp(outerAngle, 2 * Mathf.PI - outerAngle, from));
                Vector3 outerTo = center + SkyArc(radius, tilt + Mathf.Lerp(outerAngle, 2 * Mathf.PI - outerAngle, to));
                Vector3 innerFrom = cutCenter + SkyArc(cutRadius, tilt + Mathf.Lerp(innerAngle, 2 * Mathf.PI - innerAngle, from));
                Vector3 innerTo = cutCenter + SkyArc(cutRadius, tilt + Mathf.Lerp(innerAngle, 2 * Mathf.PI - innerAngle, to));
                if (i == 0) draft.Triangle(outerFrom, outerTo, innerTo);
                else if (i == segments - 1) draft.Triangle(outerFrom, outerTo, innerFrom);
                else draft.Quad(outerFrom, outerTo, innerTo, innerFrom);
            }
        }

        private static Vector3 SkyArc(float radius, float angle) =>
            new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius;

        private static void StarDiamond(CampusMeshDraft draft, Vector3 center, float width, float height)
        {
            draft.Quad(center + Vector3.right * width, center + Vector3.up * height,
                center - Vector3.right * width, center - Vector3.up * height);
        }

        private void AnimatePrologueSky(float dt, bool still)
        {
            if (!prologueSkyOrbit || still) return;
            prologueSkyTime += Mathf.Min(dt, .05f);
            prologueSkyOrbit.localRotation = Quaternion.Euler(0, 0, 11f + Mathf.Sin(prologueSkyTime * .48f) * 4f);
        }

        private void ResetPrologueSky()
        {
            prologueSkyOrbit = null;
            prologueSkyTime = 0;
        }
    }
}
