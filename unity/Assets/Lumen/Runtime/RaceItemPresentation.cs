using UnityEngine;

namespace Lumen.Runtime
{
    // The effects contain no race state. The offline race or online snapshot controls their visibility.
    internal sealed class RaceItemPresentation : MonoBehaviour
    {
        private enum Kind { Shield, Trap, Pulse, Magnet, Impact }
        private enum ShieldPhase { Off, Charging, Holding, Expiring, Blocked }

        private Kind kind;
        private Transform primary, secondary, accent;
        private Transform reserveTrace, shieldFlare;
        private Renderer primaryRenderer, accentRenderer;
        private Material idleMaterial, activeMaterial;
        private ShieldPhase shieldPhase;
        private bool protectedKart, trapArmed, reducedMotion;
        private bool hasReserve, pulseImpact;
        private float age, lifetime, reach;

        internal void ConfigureShield(Transform shell, Transform trace, Transform reserve, MeshRenderer spark, Transform flare,
            Material holding, Material blocked)
        {
            kind = Kind.Shield;
            primary = shell;
            secondary = trace;
            reserveTrace = reserve;
            shieldFlare = flare;
            accent = spark.transform;
            accentRenderer = spark;
            idleMaterial = holding;
            activeMaterial = blocked;
        }

        internal void SetShield(bool visible, bool reduced, int charges)
        {
            reducedMotion = reduced;
            hasReserve = charges > 1;
            if (protectedKart == visible) return;
            protectedKart = visible;
            if (shieldPhase == ShieldPhase.Blocked) return;
            if (!visible && !Application.isPlaying) { ResetShield(); return; }
            SetShieldPhase(visible ? ShieldPhase.Charging : ShieldPhase.Expiring);
        }

        internal void BlockShield(bool reduced)
        {
            reducedMotion = reduced;
            SetShieldPhase(ShieldPhase.Blocked);
        }

        internal void ResetShield()
        {
            shieldPhase = ShieldPhase.Off;
            protectedKart = false;
            gameObject.SetActive(false);
        }

        private void SetShieldPhase(ShieldPhase phase)
        {
            shieldPhase = phase;
            age = 0;
            gameObject.SetActive(true);
            DrawShield();
        }

        private void DrawShield()
        {
            bool blocked = shieldPhase == ShieldPhase.Blocked;
            bool expiring = shieldPhase == ShieldPhase.Expiring;
            if (blocked && age >= .42f || expiring && age >= .28f)
            {
                if (protectedKart) SetShieldPhase(ShieldPhase.Holding);
                else ResetShield();
                return;
            }

            if (shieldPhase == ShieldPhase.Charging && age >= .30f)
            {
                shieldPhase = ShieldPhase.Holding;
                age = 0;
            }

            float t = Mathf.Clamp01(age / (blocked ? .42f : .30f));
            float scale = shieldPhase switch
            {
                ShieldPhase.Charging => reducedMotion ? 1 : Mathf.Lerp(.44f, 1, EaseOut(t)) + .11f * Mathf.Sin(t * Mathf.PI),
                ShieldPhase.Expiring => reducedMotion ? 1 : Mathf.Lerp(1, .32f, t * t),
                ShieldPhase.Blocked => reducedMotion ? 1 : 1 + .20f * Mathf.Sin(t * Mathf.PI * 2) * (1 - t),
                _ => 1
            };
            float height = shieldPhase == ShieldPhase.Charging && !reducedMotion ? Mathf.Lerp(.37f, scale, t) : scale;
            primary.localScale = new Vector3(scale, expiring && !reducedMotion ? scale * scale : height, scale);
            secondary.localScale = Vector3.one * scale;
            secondary.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : Time.time * 74f, 0);
            if (reserveTrace.gameObject.activeSelf != hasReserve) reserveTrace.gameObject.SetActive(hasReserve);
            if (hasReserve)
            {
                reserveTrace.localScale = Vector3.one * (.77f * scale);
                reserveTrace.localPosition = Vector3.up * (.62f * scale);
                reserveTrace.localRotation = Quaternion.Euler(0, reducedMotion ? 42f : 42f - Time.time * 92f, 0);
            }
            bool charging = shieldPhase == ShieldPhase.Charging;
            bool showFlare = blocked || charging && !reducedMotion;
            if (shieldFlare.gameObject.activeSelf != showFlare) shieldFlare.gameObject.SetActive(showFlare);
            if (showFlare)
            {
                float spread = reducedMotion ? 0 : EaseOut(t);
                shieldFlare.localPosition = Vector3.up * (blocked ? .64f + .48f * spread : .12f + 1.28f * spread);
                float flareSize = blocked ? Mathf.Lerp(.81f, 1.64f, spread) : Mathf.Lerp(.62f, 1.02f, spread);
                shieldFlare.localScale = new Vector3(flareSize, 1, flareSize * 1.20f);
                shieldFlare.localRotation = Quaternion.Euler(blocked ? 15 : 0, 17, 0);
            }
            accentRenderer.enabled = blocked || charging;
            if (accentRenderer.enabled)
            {
                var material = blocked ? activeMaterial : idleMaterial;
                if (accentRenderer.sharedMaterial != material) accentRenderer.sharedMaterial = material;
                float settle = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, 1, t));
                accent.localScale = Vector3.one * (reducedMotion ? .90f : Mathf.Lerp(.67f, blocked ? 1.70f : 1.14f, EaseOut(t)) * settle);
                accent.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : t * 66f, 0);
            }
        }

        internal void ConfigureTrap(MeshRenderer ring, Transform deck, MeshRenderer glyph, Material pending, Material armed, bool reduced)
        {
            kind = Kind.Trap;
            primary = ring.transform;
            secondary = deck;
            accent = glyph.transform;
            primaryRenderer = ring;
            accentRenderer = glyph;
            idleMaterial = pending;
            activeMaterial = armed;
            reducedMotion = reduced;
            DrawTrap();
            enabled = !reducedMotion;
        }

        internal void SetTrapArmed(bool value)
        {
            if (trapArmed == value) return;
            trapArmed = value;
            age = 0;
            var material = trapArmed ? activeMaterial : idleMaterial;
            primaryRenderer.sharedMaterial = material;
            accentRenderer.sharedMaterial = material;
            DrawTrap();
        }

        private void DrawTrap()
        {
            float phase = reducedMotion ? 0 : age * (trapArmed ? 5.4f : 12f);
            float settle = reducedMotion ? 0 : 1 - EaseOut(Mathf.Clamp01(age / .38f));
            float ringSize = trapArmed ? 1f + .11f * settle + .035f * Mathf.Sin(phase)
                : 1 - .25f * settle;
            primary.localScale = new Vector3(ringSize, 1, ringSize);
            primary.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : age * (trapArmed ? 28f : -155f), 0);
            secondary.localScale = Vector3.one * (1 - .19f * settle);
            accent.localPosition = Vector3.up * (.17f + .13f * settle + .038f * Mathf.Sin(phase));
            accent.localScale = Vector3.one * (trapArmed ? 1 + .06f * Mathf.Sin(phase) : .82f + .13f * Mathf.Sin(phase));
            accent.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : age * (trapArmed ? 38f : -82f), 0);
        }

        internal void ConfigureCast(Transform ribbons, Transform head, Transform sparks, float length, bool magnet, bool reduced)
        {
            kind = magnet ? Kind.Magnet : Kind.Pulse;
            primary = ribbons;
            secondary = head;
            accent = sparks;
            reach = length;
            lifetime = magnet ? .55f : .42f;
            reducedMotion = reduced;
            DrawCast();
        }

        private void DrawCast()
        {
            float progress = Mathf.Clamp01(age / lifetime);
            bool magnet = kind == Kind.Magnet;
            float travel = reducedMotion ? .79f : magnet ? 1 - progress * progress : EaseOut(progress);
            float falloff = reducedMotion ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, 1, progress));
            float tail = (magnet ? Mathf.Lerp(.82f, .35f, progress) : Mathf.Lerp(.57f, 1.14f, travel)) * falloff;
            primary.localScale = new Vector3(tail, tail, reach * (magnet || reducedMotion ? 1 : Mathf.Lerp(.13f, 1, travel)));
            primary.localRotation = Quaternion.Euler(0, 0, reducedMotion ? 0 : progress * (magnet ? -155f : 57f));
            secondary.localPosition = Vector3.forward * (.18f + travel * (reach - .18f));
            secondary.localRotation = Quaternion.Euler(0, 0, reducedMotion ? 0 : progress * (magnet ? -110f : 18f));
            secondary.localScale = Vector3.one * (reducedMotion ? .82f : Mathf.Lerp(.63f, 1.08f, magnet ? 1 - travel : travel) * falloff);
            accent.localPosition = secondary.localPosition;
            accent.localScale = Vector3.one * (reducedMotion ? .65f : Mathf.Lerp(.32f, .96f, travel) * falloff);
        }

        internal void ConfigureImpact(Transform ring, Transform burst, Transform sparks, bool pulse, bool reduced)
        {
            kind = Kind.Impact;
            primary = ring;
            secondary = burst;
            accent = sparks;
            pulseImpact = pulse;
            reducedMotion = reduced;
            lifetime = pulse ? .45f : .53f;
            DrawImpact();
        }

        private void DrawImpact()
        {
            float t = Mathf.Clamp01(age / lifetime);
            float spread = EaseOut(t);
            float settle = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.56f, 1, t));
            float ripple = reducedMotion ? .96f : Mathf.Lerp(.40f, pulseImpact ? 1.56f : 1.76f, spread) * settle;
            float radius = reducedMotion ? .89f : Mathf.Lerp(.65f, 1.33f, spread) * settle;
            float height = reducedMotion ? .89f : Mathf.Lerp(.59f, 1.36f, spread) * settle;
            primary.localScale = new Vector3(ripple, 1, ripple);
            secondary.localScale = new Vector3(radius, height, radius);
            secondary.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : spread * (pulseImpact ? -37f : 66f), 0);
            accent.localPosition = Vector3.up * (reducedMotion ? .04f : spread * (pulseImpact ? .19f : .04f));
            accent.localScale = Vector3.one * (reducedMotion ? .78f : Mathf.Lerp(.48f, 1.54f, spread) * settle);
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (lifetime > 0 && age >= lifetime) { Destroy(gameObject); return; }
            switch (kind)
            {
                case Kind.Shield: DrawShield(); break;
                case Kind.Trap: DrawTrap(); break;
                case Kind.Impact: DrawImpact(); break;
                default: DrawCast(); break;
            }
        }

        private static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
    }
}
