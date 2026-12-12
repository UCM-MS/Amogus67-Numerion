using UnityEngine;

namespace Lumen.World
{
    /// <summary>Presentation-only cockpit, seated explorer and companion side seat.</summary>
    public sealed class RacePassengers : MonoBehaviour
    {
        private const float DriverScale = .57f;
        internal const float WheelGripRadius = .153f;
        private static readonly Vector3 DriverHip = new Vector3(-.075f, .655f, -.245f);
        private static readonly Color Upholstery = new Color(.10f, .16f, .22f);
        private static readonly Color Brass = new Color(.82f, .65f, .37f);
        private static readonly Color Signal = new Color(.29f, .91f, .98f);
        private static Mesh wheelRim;
        private AvatarVisual driver;
        private Transform cockpit, wheel, petSeat, pet, itemSignal;
        private CompanionModelMotion petMotion;
        private int petStyle, petGear;
        private string driverName;
        private bool driverNameVisible;
        private Vector3 previousPosition;
        private float steer, itemAmount, itemPhase, pitch, travelSpeed, ridePhase;
        private bool hasPosition;

        public static RacePassengers Create(Transform kart, AvatarAppearance look, int petVisual)
        {
            if (!kart) return null;
            var passengers = kart.GetComponent<RacePassengers>();
            if (!passengers)
            {
                passengers = kart.gameObject.AddComponent<RacePassengers>();
                passengers.BuildFittings();
            }
            passengers.ApplyAppearance(look, petVisual);
            passengers.steer = passengers.pitch = passengers.travelSpeed = passengers.ridePhase = 0;
            passengers.hasPosition = false;
            passengers.SetItemActive(0);
            passengers.PoseDriver();
            return passengers;
        }

        public void ApplyAppearance(AvatarAppearance look, int petVisual)
        {
            var driverLook = look?.Copy() ?? new AvatarAppearance();
            int gear = driverLook.PetGear;
            driverLook.Pet = 0;
            driverLook.PetGear = 0;
            if (!driver)
            {
                driver = AvatarFactory.Create("Jazdec", driverLook);
                driver.transform.SetParent(cockpit, false);
                driver.transform.localPosition = DriverHip - Vector3.up * (.72f * DriverScale);
                driver.transform.localScale = Vector3.one * DriverScale;
                driver.SetNameVisible(false);
            }
            else if (!SameDriverLook(driver.Appearance, driverLook)) driver.ApplyAppearance(driverLook);

            int style = Mathf.Clamp(petVisual, 0, CompanionModels.MaximumVisualId);
            if (style != petStyle || gear != petGear)
            {
                if (pet)
                {
                    pet.gameObject.SetActive(false);
                    if (Application.isPlaying) Destroy(pet.gameObject); else DestroyImmediate(pet.gameObject);
                }
                petStyle = style;
                petGear = gear;
                pet = CompanionModels.Build(petSeat, style, Brass, gear);
                petMotion = pet ? pet.GetComponent<CompanionModelMotion>() : null;
                if (pet)
                {
                    FitCompanionToSeat(pet);
                    if (petMotion) petMotion.ExternalDriver = true;
                }
            }
            if (petMotion) petMotion.ResetPose();
            PoseDriver();
        }

        public void SetItemActive(float amount)
        {
            itemAmount = float.IsFinite(amount) ? Mathf.Clamp01(amount) : 0;
            bool visible = itemAmount > .01f;
            if (itemSignal.gameObject.activeSelf != visible)
            {
                itemPhase = 0;
                itemSignal.localRotation = Quaternion.identity;
                itemSignal.gameObject.SetActive(visible);
            }
            if (visible) itemSignal.localScale = Vector3.one * Mathf.Lerp(.7f, 1.18f, itemAmount);
        }

        public void SetDriverName(string name, bool visible = true)
        {
            if (!driver) return;
            name ??= "";
            if (driverName != name)
            {
                driverName = name;
                driver.SetName(name);
            }
            if (driverNameVisible != visible)
            {
                driverNameVisible = visible;
                driver.SetNameVisible(visible);
            }
        }

        public void Tick(float dt, float steering, bool reduceMotion)
        {
            if (!float.IsFinite(dt) || dt <= 0 || WorldAnimation.Frozen) return;
            dt = Mathf.Min(dt, .1f);
            float target = float.IsFinite(steering) ? Mathf.Clamp(steering, -1, 1) : 0;
            steer = Mathf.Lerp(steer, target, 1 - Mathf.Exp(-dt * 17));
            Vector3 currentPosition = transform.position;
            Vector3 offset = currentPosition - previousPosition;
            offset.y = 0;
            float measuredSpeed = hasPosition && offset.sqrMagnitude < 36 ? offset.magnitude / dt : travelSpeed;
            previousPosition = currentPosition;
            hasPosition = true;
            float priorSpeed = travelSpeed;
            travelSpeed = Mathf.Lerp(travelSpeed, Mathf.Clamp(measuredSpeed, 0, 23), 1 - Mathf.Exp(-dt * 5));
            float pitchTarget = Mathf.Clamp((priorSpeed - travelSpeed) / dt * .35f, -7f, 6f);
            pitch = Mathf.Lerp(pitch, pitchTarget, 1 - Mathf.Exp(-dt * 8));
            ridePhase = Mathf.Repeat(ridePhase + dt * (2 + .49f * travelSpeed), 2 * Mathf.PI);
            PoseDriver(reduceMotion ? 0 : itemAmount, !reduceMotion);
            if (petMotion && !reduceMotion)
            {
                petMotion.SetAttention(new Vector3(steer * .36f, -.10f + pitch * .023f, 1));
                petMotion.ApplyPose(dt, itemAmount > .1f ? CompanionPose.Greet : CompanionPose.Sit, .43f);
                pet.localRotation = Quaternion.Euler(pitch * .67f, steer * 6.3f, steer * -7.5f);
            }
            if (itemSignal.gameObject.activeSelf && !reduceMotion)
            {
                itemPhase = Mathf.Repeat(itemPhase + dt * 160f, 360f);
                itemSignal.localRotation = Quaternion.Euler(0, itemPhase, 0);
            }
        }

        private void PoseDriver(float excited = 0, bool motion = true)
        {
            wheel.localRotation = Quaternion.Euler(-20, 0, -steer * 34);
            float roadMotion = Mathf.Clamp01(travelSpeed / 9f);
            driver.PoseRaceSeat(wheel, steer, excited, motion ? pitch : 0, motion ? Mathf.Sin(ridePhase) * .009f * roadMotion : 0);
        }

        private void BuildFittings()
        {
            foreach (string pilotPart in new[] { "Kart pilot jacket", "Kart pilot helmet", "Kart pilot visor" })
            {
                var piece = transform.Find(pilotPart);
                if (piece) piece.gameObject.SetActive(false);
            }

            cockpit = Pivot("Race cockpit", transform, Vector3.zero);
            Box("Driver padded seat", cockpit, DriverHip - Vector3.up * .052f, new Vector3(.44f, .105f, .42f), Upholstery);
            var back = Box("Driver stitched backrest", cockpit, DriverHip + new Vector3(0, .10f, -.15f), new Vector3(.43f, .34f, .10f), Upholstery);
            back.localRotation = Quaternion.Euler(-12, 0, 0);
            Box("Driver backrest piping", back, new Vector3(0, .43f, -.38f), new Vector3(.83f, .17f, .15f), Brass);

            Vector3 wheelCentre = new Vector3(DriverHip.x, .91f, -.034f);
            var column = AvatarFactory.Part("Steering column", PrimitiveType.Cylinder, cockpit, wheelCentre + new Vector3(0, -.12f, .075f),
                new Vector3(.074f, .145f, .074f), Brass, .5f);
            column.localRotation = Quaternion.Euler(28, 0, 0);
            wheel = Pivot("Working steering wheel", cockpit, wheelCentre);
            var rim = new GameObject("Steering wheel rim");
            rim.transform.SetParent(wheel, false);
            rim.AddComponent<MeshFilter>().sharedMesh = wheelRim ? wheelRim : (wheelRim = BuildWheelRim());
            rim.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("racing wheel grip", Upholstery, 0, .27f);
            Box("Steering horizontal spoke", wheel, Vector3.zero, new Vector3(.30f, .036f, .033f), Brass);
            Box("Steering lower spoke", wheel, Vector3.down * .075f, new Vector3(.033f, .13f, .036f), Brass);
            AvatarFactory.Part("Steering badge", PrimitiveType.Sphere, wheel, Vector3.back * .027f, new Vector3(.078f, .078f, .04f), Signal, .25f);

            petSeat = Pivot("Companion side seat", cockpit, new Vector3(.53f, .584f, -.17f));
            Box("Companion seat chassis bracket", petSeat, new Vector3(-.15f, -.11f, 0), new Vector3(.56f, .11f, .44f), Brass);
            Box("Companion padded cushion", petSeat, Vector3.down * .048f, new Vector3(.43f, .096f, .49f), Upholstery);
            Box("Companion safety backrest", petSeat, new Vector3(0, .095f, -.207f), new Vector3(.45f, .24f, .076f), Upholstery);
            Box("Companion side rail", petSeat, new Vector3(.193f, .066f, -.027f), new Vector3(.053f, .15f, .365f), Brass);
            Box("Companion front bolster", petSeat, new Vector3(0, .036f, .217f), new Vector3(.43f, .10f, .056f), Upholstery);

            itemSignal = Pivot("Active item signal", cockpit, new Vector3(.52f, 1.16f, -.25f));
            var gem = Box("Item charge crystal", itemSignal, Vector3.zero, Vector3.one * .104f, Signal);
            gem.localRotation = Quaternion.Euler(35, 45, 35);
            gem.GetComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("race item active crystal", Signal, .2f, .67f, 1.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                var ray = Box("Item activation spark", itemSignal, new Vector3(side * .134f, .016f, 0), new Vector3(.025f, .091f, .025f), Brass);
                ray.localRotation = Quaternion.Euler(0, 0, side * 31);
                ray.GetComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("race item active sparks", Brass, .1f, .54f, .75f);
            }
            itemSignal.gameObject.SetActive(false);
        }

        private static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            var result = new GameObject(name).transform;
            result.SetParent(parent, false);
            result.localPosition = position;
            return result;
        }

        private static Transform Box(string name, Transform parent, Vector3 position, Vector3 scale, Color color) =>
            AvatarFactory.Part(name, PrimitiveType.Cube, parent, position, scale, color);

        private static bool SameDriverLook(AvatarAppearance a, AvatarAppearance b) => a != null
            && a.SkinIndex == b.SkinIndex && a.ColorIndex == b.ColorIndex && a.Hair == b.Hair
            && a.Hat == b.Hat && a.Backpack == b.Backpack && a.Accessory == b.Accessory;

        private static void FitCompanionToSeat(Transform companion)
        {
            var bounds = new Bounds();
            bool found = false;
            foreach (var filter in companion.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    point = companion.InverseTransformPoint(filter.transform.TransformPoint(point));
                    if (found) bounds.Encapsulate(point); else { bounds = new Bounds(point, Vector3.zero); found = true; }
                }
            }
            if (!found) return;
            float scale = Mathf.Min(.49f, .39f / Mathf.Max(.01f, bounds.size.x),
                .39f / Mathf.Max(.01f, bounds.size.z), .48f / Mathf.Max(.01f, bounds.size.y));
            companion.localScale = Vector3.one * scale;
            companion.localPosition = new Vector3(-bounds.center.x * scale, .026f - bounds.min.y * scale, -bounds.center.z * scale);
        }

        private static Mesh BuildWheelRim()
        {
            const int ringSteps = 24, tubeSteps = 8;
            const float circle = 2 * Mathf.PI, gripThickness = .022f;
            var draft = new CampusMeshDraft();
            Vector3 Point(int ring, int tube)
            {
                float a = ring * circle / ringSteps, b = tube * circle / tubeSteps;
                float radius = WheelGripRadius + gripThickness * Mathf.Cos(b);
                return new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, gripThickness * Mathf.Sin(b));
            }
            for (int ring = 0; ring < ringSteps; ring++)
                for (int tube = 0; tube < tubeSteps; tube++)
                    draft.Quad(Point(ring, tube), Point(ring + 1, tube), Point(ring + 1, tube + 1), Point(ring, tube + 1));
            return draft.ToMesh("Shared kart steering rim");
        }
    }

    public sealed partial class AvatarVisual
    {
        internal void PoseRaceSeat(Transform wheel, float steering, float excited, float pitch, float vibration)
        {
            if (!model || !wheel) return;
            model.localPosition = Vector3.up * vibration;
            model.localRotation = Quaternion.Euler(pitch * .61f, steering * 2f, -steering * 4.5f);
            head.localRotation = Quaternion.Euler(4 - excited * 7 + pitch * .35f, steering * 11, steering * 2.5f);
            PoseRaceLeg(legLeft, kneeLeft, ankleLeft, -1);
            PoseRaceLeg(legRight, kneeRight, ankleRight, 1);
            PoseRaceHand(armLeft, elbowLeft, handLeft, wheel, -1);
            PoseRaceHand(armRight, elbowRight, handRight, wheel, 1);
        }

        private static void PoseRaceLeg(Transform leg, Transform knee, Transform ankle, int side)
        {
            leg.localRotation = Quaternion.Euler(-81, side * 7, side * 2);
            knee.localRotation = Quaternion.Euler(83, 0, 0);
            ankle.localRotation = Quaternion.Inverse(leg.localRotation * knee.localRotation);
        }

        private void PoseRaceHand(Transform arm, Transform elbow, Transform hand, Transform wheel, int side)
        {
            Vector3 shoulder = arm.position;
            Vector3 grip = wheel.TransformPoint(Vector3.right * (side * RacePassengers.WheelGripRadius));
            float upper = Vector3.Distance(shoulder, elbow.position), lower = Vector3.Distance(elbow.position, hand.position);
            Vector3 reach = grip - shoulder;
            float distance = Mathf.Clamp(reach.magnitude, .03f, upper + lower - .001f);
            Vector3 direction = reach.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(-model.up + model.right * (side * .35f), direction).normalized;
            float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
            float down = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            Vector3 elbowPoint = shoulder + direction * along + bend * down;
            arm.rotation = RaceArmRotation(elbowPoint - shoulder);
            elbow.rotation = RaceArmRotation(shoulder + direction * distance - elbow.position);
            hand.rotation = wheel.rotation * Quaternion.Euler(85, 0, side * 11);
        }

        private Quaternion RaceArmRotation(Vector3 down)
        {
            Vector3 up = -down.normalized;
            return Quaternion.LookRotation(Vector3.Cross(model.right, up), up);
        }
    }
}
