using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private Transform pulseViewEmitter;
        private GameObject pulseMuzzleGlow;
        private Transform pulseChargeCell;
        private float pulseViewKick, pulseMuzzleUntil, pulseWalkCycle;
        private int pulseViewWeapon = -1;
        private bool pulseViewReady;
        private Vector3 pulsePreviousEye;

        private Ray PulseAimRay() =>
            new Ray(PlayerPosition + Vector3.up * 1.42f, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward);

        private void UpdatePulseView(float dt)
        {
            var camera = ViewCamera.transform;
            var aim = PulseAimRay();
            Vector3 eye = LocalRenderPosition + Vector3.up * 1.42f;
            bool reduceMotion = Save.Options.ReduceMotion;
            float feedback = reduceMotion ? 0 : pulseViewKick;
            if (pulseFirstPerson) camera.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, 0));
            else
            {
                var facing = Quaternion.Euler(0, yaw, 0);
                Vector3 offset = facing * new Vector3(.76f, .53f + pitch * .007f, -2.78f);
                bool cut = !pulseViewReady || (pulsePreviousEye - eye).sqrMagnitude > 12;
                Vector3 previous = cut || reduceMotion ? eye + offset : camera.position + eye - pulsePreviousEye;
                camera.position = cameraCollision.Resolve(eye, offset, previous, offline.transform, cut || reduceMotion ? 1 : dt);
                float nearest = PulseObstacleDistance(aim, pulsePlayer.Emitter.Range);
                if (PulseArenaOnlineActive)
                {
                    foreach (var peer in pulsePeers.Values)
                        if (peer.Avatar && peer.Present && PulseBodyHit(aim, peer.AuthoritativePosition, nearest, out float distance))
                            nearest = distance;
                }
                else
                {
                    foreach (var fighter in pulseFighters)
                        if (fighter != pulsePlayer && !fighter.IsOut && PulseBodyHit(aim, fighter.Actor.position, nearest, out float distance))
                            nearest = distance;
                }
                camera.rotation = Quaternion.LookRotation(aim.GetPoint(Mathf.Max(.45f, nearest)) - camera.position);
            }
            offlineAvatar.SetVisible(!pulseFirstPerson && !pulsePlayer.IsOut && (camera.position - eye).sqrMagnitude > .78f);
            pulsePreviousEye = eye;
            pulseViewReady = true;
            cameraReady = false;
            pulseViewKick *= Mathf.Exp(-17 * dt);
            bool visible = pulseFirstPerson && !pulsePlayer.IsOut && !ModalOpen;
            if (visible && (!pulseViewEmitter || pulseViewWeapon != pulsePlayer.Weapon))
            {
                if (pulseViewEmitter)
                {
                    pulseViewEmitter.gameObject.SetActive(false);
                    Destroy(pulseViewEmitter.gameObject);
                }
                BuildPulseView(pulsePlayer.Weapon);
            }
            if (!pulseViewEmitter) return;
            pulseViewEmitter.gameObject.SetActive(visible);
            bool flashing = visible && Time.unscaledTime < pulseMuzzleUntil;
            pulseMuzzleGlow.SetActive(flashing);
            if (!visible) return;
            if (flashing)
            {
                float flash = Mathf.Clamp01((pulseMuzzleUntil - Time.unscaledTime) * 16);
                pulseMuzzleGlow.transform.localRotation = Quaternion.Euler(0, flash * 55, 45 + flash * 70);
                pulseMuzzleGlow.transform.localScale = Vector3.one * Mathf.Lerp(.025f, .14f, flash);
            }

            float movement = reduceMotion ? 0 : Mathf.Clamp01(offlineGroundSpeed / 5.4f);
            pulseWalkCycle += dt * (3 + movement * 7);
            float reloading = Mathf.Max(0, PulseArenaReloadProgress);
            float dip = Mathf.Sin(reloading * Mathf.PI);
            float kick = pulseViewWeapon switch { 1 => .73f, 2 => 1.32f, 3 => .82f, 4 => 1.48f, _ => 1 };
            pulseViewEmitter.localPosition = new Vector3(.24f + Mathf.Sin(pulseWalkCycle) * .012f * movement,
                -.23f + Mathf.Sin(pulseWalkCycle * 2) * .013f * movement - dip * .11f, .55f - feedback * .10f * kick);
            pulseViewEmitter.localRotation = Quaternion.Euler(-4 + dip * 23 - feedback * 10 * kick, -4 - dip * 14, dip * 12);
            pulseChargeCell.localPosition = new Vector3(0, -.057f - dip * .081f, .11f - dip * .057f);
            pulseChargeCell.localRotation = Quaternion.Euler(0, dip * 45, dip * 13);
        }

        private void SignalPulseViewShot()
        {
            pulseViewKick = Mathf.Min(1.35f, pulseViewKick + .9f);
            pulseMuzzleUntil = Time.unscaledTime + (pulsePlayer.Emitter.Damage == 2 ? .089f : .061f);
        }

        private void BuildPulseView(int weapon)
        {
            pulseViewWeapon = weapon;
            pulseViewEmitter = new GameObject("Pulzný vysielač · pohľad hráča").transform;
            pulseViewEmitter.SetParent(ViewCamera.transform, false);
            float barrel = weapon switch { 1 => -.036f, 2 => .085f, 3 => .052f, 4 => -.061f, _ => 0 };
            var dark = LumenMaterials.Get("pulse view graphite", new Color(.10f, .17f, .21f), .54f, .43f);
            var steel = LumenMaterials.Get("pulse view enamel", new Color(.32f, .46f, .50f), .38f, .53f);
            var amber = LumenMaterials.Get("pulse view accent", new Color(.99f, .66f, .30f), .37f, .53f);
            var plasma = LumenMaterials.Get("pulse view core " + weapon, PulseEmitter.Get(weapon).Color, .18f, .54f, 1.8f);
            EmitterPiece("Telo", new Vector3(0, 0, .08f + barrel * .5f), new Vector3(.155f, .142f, .40f + barrel), dark);
            EmitterPiece("Horné puzdro", new Vector3(0, .055f, .12f + barrel * .5f), new Vector3(.175f, .064f, .33f + barrel), steel);
            EmitterPiece("Rukoväť", new Vector3(0, -.11f, -.018f), new Vector3(.088f, .16f, .10f), dark, Quaternion.Euler(-18, 0, 0));
            EmitterPiece("Medzikružie", new Vector3(0, .008f, .295f + barrel), new Vector3(.128f, .098f, .058f), amber);
            pulseChargeCell = EmitterPiece("Zásobník energie", new Vector3(0, -.057f, .11f), new Vector3(.119f, .09f, .14f), plasma).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                EmitterPiece("Svetelný pás", new Vector3(side * .081f, .017f, .145f), new Vector3(.01f, .019f, .22f + barrel), plasma);
                if (weapon == 0) continue;
                for (int fin = 0; fin < 3; fin++)
                    EmitterPiece("Chladiace rebro", new Vector3(side * .096f, .021f, .10f + fin * .049f),
                        new Vector3(.045f, .091f, .024f), fin == 1 ? plasma : steel, Quaternion.Euler(24, 0, side * 18));
            }
            EmitterPiece("Ústie vysielača", new Vector3(0, .008f, .333f + barrel), new Vector3(.064f, .055f, .032f), plasma);
            if (weapon == 2)
                EmitterPiece("Fázový kryštál", new Vector3(0, .114f, .226f), new Vector3(.063f, .070f, .18f), plasma, Quaternion.Euler(0, 0, 45));
            else if (weapon == 3)
            {
                EmitterPiece("Optický kanál", new Vector3(0, .086f, .236f), new Vector3(.038f, .026f, .208f), plasma);
                for (int side = -1; side <= 1; side += 2)
                    EmitterPiece("Sústredná šošovka", new Vector3(side * .043f, .013f, .355f + barrel),
                        new Vector3(.051f, .014f, .051f), plasma, Quaternion.Euler(90, 0, 0), PrimitiveType.Cylinder);
            }
            else if (weapon == 4)
            {
                EmitterPiece("Impulzná komora", new Vector3(0, .038f, .163f), new Vector3(.147f, .075f, .147f),
                    amber, Quaternion.Euler(90, 0, 0), PrimitiveType.Cylinder);
                for (int side = -1; side <= 1; side += 2)
                    EmitterPiece("Čeľusť komory", new Vector3(side * .088f, .008f, .282f),
                        new Vector3(.047f, .104f, .132f), amber, Quaternion.Euler(0, side * 10, 0));
            }
            pulseMuzzleGlow = EmitterPiece("Záblesk pulzu", new Vector3(0, .008f, .37f + barrel),
                new Vector3(.093f, .093f, .12f), plasma, Quaternion.Euler(0, 0, 45));
            pulseMuzzleGlow.SetActive(false);
        }

        private GameObject EmitterPiece(string name, Vector3 center, Vector3 size, Material material,
            Quaternion? rotation = null, PrimitiveType shape = PrimitiveType.Cube)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(pulseViewEmitter, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            if (rotation.HasValue) part.transform.localRotation = rotation.Value;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part;
        }
    }
}
