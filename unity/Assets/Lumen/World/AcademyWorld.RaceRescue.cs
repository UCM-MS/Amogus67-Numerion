using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        internal static RaceRescueDrone BuildRaceRescueDrone(Transform parent) => new Builder(false).RaceRescue(parent);

        private sealed partial class Builder
        {
            public RaceRescueDrone RaceRescue(Transform parent)
            {
                var drone = MathGroup("Rescue / academy lift drone", parent, Vector3.zero);
                Shape("Rescue drone hull", PrimitiveType.Sphere, drone, Vector3.zero,
                    new Vector3(1.17f, .36f, .76f), CircuitCopper, false, .25f);
                Shape("Rescue drone belly", PrimitiveType.Sphere, drone, Vector3.down * .11f,
                    new Vector3(.73f, .24f, .52f), CircuitNavy, false, .25f);
                Shape("Rescue drone navigation light", PrimitiveType.Cube, drone, new Vector3(0, .03f, -.34f),
                    new Vector3(.37f, .095f, .05f), CircuitAqua, false, 0, .45f, 1);
                var rotors = new Transform[2];
                for (int i = 0; i < rotors.Length; i++)
                {
                    float side = i == 0 ? -1 : 1;
                    Shape("Rescue drone rotor arm", PrimitiveType.Cube, drone, new Vector3(side * .65f, .015f, 0),
                        new Vector3(.62f, .09f, .14f), CircuitNavy, false);
                    Vector3 rotorAt = new Vector3(side * .97f, .105f, 0);
                    Torus("Rescue drone rotor cage", drone, rotorAt, .30f, .041f, CircuitCopper, Vector3.zero);
                    var rotor = rotors[i] = MathGroup("Rescue drone rotor", drone, rotorAt);
                    Shape("Rescue drone blade", PrimitiveType.Cube, rotor, Vector3.zero,
                        new Vector3(.47f, .028f, .066f), CircuitWhite, false);
                    Shape("Rescue drone blade", PrimitiveType.Cube, rotor, Vector3.zero,
                        new Vector3(.066f, .028f, .47f), CircuitWhite, false);
                }

                var tow = Shape("Rescue drone lift beam", PrimitiveType.Cylinder, parent, Vector3.zero,
                    Vector3.one, CircuitAqua, false, 0, .4f, .8f).transform;
                var hoop = MathGroup("Rescue drone lift ring", parent, Vector3.zero);
                Torus("Rescue drone lift ring glow", hoop, Vector3.zero, .81f, .037f, CircuitAqua, Vector3.zero);
                var result = new RaceRescueDrone(drone, rotors, tow, hoop);
                result.Hide();
                return result;
            }
        }
    }

    internal sealed class RaceRescueDrone
    {
        private readonly Transform body, tow, hoop;
        private readonly Transform[] rotors;

        public RaceRescueDrone(Transform body, Transform[] rotors, Transform tow, Transform hoop)
        { this.body = body; this.rotors = rotors; this.tow = tow; this.hoop = hoop; }

        public bool Exists => body;

        public void Present(Vector3 kart, Quaternion heading, float progress, bool reducedMotion)
        {
            float approach = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .24f, progress));
            float departure = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.86f, 1, progress));
            Vector3 drone = kart + Vector3.up * (1.82f + .62f * (1 - approach) + .75f * departure)
                + heading * Vector3.right * (1 - approach + .85f * departure);
            body.SetPositionAndRotation(drone, heading);
            body.gameObject.SetActive(true);
            float spin = reducedMotion ? 0 : progress * 1120;
            rotors[0].localRotation = Quaternion.Euler(0, spin, 0);
            rotors[1].localRotation = Quaternion.Euler(0, -spin, 0);

            bool attached = progress >= .14f && progress < .90f;
            tow.gameObject.SetActive(attached);
            hoop.gameObject.SetActive(attached);
            if (!attached) return;
            Vector3 upper = drone - Vector3.up * .16f;
            Vector3 lower = kart + Vector3.up * .49f;
            Vector3 beam = upper - lower;
            tow.SetPositionAndRotation((upper + lower) * .5f, Quaternion.FromToRotation(Vector3.up, beam));
            tow.localScale = new Vector3(.065f, beam.magnitude * .5f, .065f);
            hoop.SetPositionAndRotation(lower, heading);
            hoop.localScale = Vector3.one * (reducedMotion ? .95f : .93f + Mathf.Sin(progress * 25) * .06f);
        }

        public void Hide()
        {
            if (body) body.gameObject.SetActive(false);
            if (tow) tow.gameObject.SetActive(false);
            if (hoop) hoop.gameObject.SetActive(false);
        }
    }
}
