using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private sealed class PulseBrain
        {
            public PulseFighter Target;
            public Vector3 Waypoint, PreparedPoint;
            public float DecideAt, ShootAt;
            public int Patrol;
        }

        private readonly PulseBrain[] pulseBrains = { new PulseBrain(), new PulseBrain(), new PulseBrain() };
        private float PulseBotCadenceScale => pulseBotDifficulty == 0 ? 1.28f : pulseBotDifficulty == 2 ? .80f : 1;

        private void PreparePulsePaths()
        {
            var marks = pulseStage.Waypoints;
            pulsePathCosts = new float[marks.Length];
            pulseFirstStep = new int[marks.Length];
            pulseVisited = new bool[marks.Length];
            pulseWalkGraph = new bool[marks.Length, marks.Length];
            for (int a = 0; a < marks.Length; a++)
                for (int b = a + 1; b < marks.Length; b++)
                    pulseWalkGraph[a, b] = pulseWalkGraph[b, a] = !pulseStage.BlocksWalk(marks[a], marks[b]);
        }

        private void ResetPulseBots()
        {
            for (int i = 0; i < pulseBrains.Length; i++) ResetPulseBot(i + 1);
        }

        private void ResetPulseBot(int slot)
        {
            var brain = pulseBrains[slot - 1];
            brain.Target = null;
            brain.Waypoint = pulseFighters[slot].Actor.position;
            brain.DecideAt = brain.ShootAt = 0;
            brain.Patrol = (slot * 3) % pulseStage.Waypoints.Length;
        }

        private void TickPulseBots(float dt)
        {
            for (int i = 1; i < pulseFighters.Length && PulseArenaActive && PulseRoundPlayable; i++)
            {
                var bot = pulseFighters[i];
                if (bot.IsOut) continue;
                var brain = pulseBrains[i - 1];
                if (pulseClock >= brain.DecideAt)
                {
                    brain.DecideAt = pulseClock + (pulseBotDifficulty == 2 ? .20f : .28f) + i * .035f;
                    SelectPulseTarget(bot, brain);
                }

                var rival = brain.Target;
                Vector3 ahead = brain.Waypoint - bot.Actor.position;
                ahead.y = 0;
                Vector3 look = rival != null ? rival.Actor.position - bot.Actor.position : ahead;
                look.y = 0;
                if (look.sqrMagnitude > .015f)
                    bot.Actor.rotation = Quaternion.RotateTowards(bot.Actor.rotation, Quaternion.LookRotation(look), 420 * dt);

                float speed = brain.ShootAt > 0 ? 1.55f : 3.45f + i * .23f;
                speed *= pulseBotDifficulty == 0 ? .85f : pulseBotDifficulty == 2 ? 1.14f : 1;
                Vector3 move = Vector3.ClampMagnitude(ahead, speed * dt);
                bot.Body.Move(move + Vector3.down * (3 * dt));
                bot.Avatar.TickTravel(dt, move.magnitude / dt, true, 0, 0);

                if (brain.ShootAt > 0)
                {
                    if (pulseClock < brain.ShootAt) continue;
                    brain.ShootAt = 0;
                    Vector3 direction = brain.PreparedPoint - bot.Chest;
                    if (direction.sqrMagnitude > .01f)
                    {
                        float spread = pulseBotDifficulty == 0 ? .58f : pulseBotDifficulty == 2 ? .17f : .30f;
                        direction += bot.Actor.right * Random.Range(-spread, spread);
                        FirePulse(bot, new Ray(bot.Chest, direction.normalized));
                    }
                    continue;
                }

                if (rival == null || rival.IsOut || rival.SafeUntil > pulseClock || !PulseCanFire(bot)) continue;
                float distance = (rival.Chest - bot.Chest).sqrMagnitude;
                float reach = Mathf.Min(bot.Emitter.Range, pulseBotDifficulty == 0 ? 18 : pulseBotDifficulty == 2 ? 32 : 24);
                if (distance > reach * reach || pulseStage.BlocksSegment(bot.Chest, rival.Chest)) continue;
                brain.PreparedPoint = rival.Chest;
                brain.ShootAt = pulseClock + (pulseBotDifficulty == 0 ? .58f : pulseBotDifficulty == 2 ? .25f : .38f) + .045f * i;
            }
        }

        private void SelectPulseTarget(PulseFighter bot, PulseBrain brain)
        {
            float nearest = float.PositiveInfinity;
            brain.Target = null;
            foreach (var rival in pulseFighters)
            {
                if (rival == bot || rival.IsOut || rival.SafeUntil > pulseClock || AreSoloPulseTeammates(bot, rival)) continue;
                float distance = (rival.Actor.position - bot.Actor.position).sqrMagnitude;
                if (pulseStage.BlocksSegment(bot.Chest, rival.Chest)) distance += 95;
                if (distance >= nearest) continue;
                nearest = distance;
                brain.Target = rival;
            }

            Vector3 position = bot.Actor.position;
            if (brain.Target == null)
            {
                var marks = pulseStage.Waypoints;
                if ((marks[brain.Patrol] - position).sqrMagnitude < 2.5f)
                    brain.Patrol = (brain.Patrol + 1) % marks.Length;
                brain.Waypoint = FindPulseWaypoint(position, marks[brain.Patrol]);
                return;
            }

            Vector3 destination = brain.Target.Actor.position;
            bool defensive = pulseBotDifficulty > 0 && (bot.ReloadAt > pulseClock || bot.GuardUntil > pulseClock);
            if (defensive && TryPulseCover(position, brain.Target.Chest, out var cover))
            {
                brain.ShootAt = 0;
                brain.Waypoint = FindPulseWaypoint(position, cover);
                return;
            }
            Vector3 away = Vector3.ProjectOnPlane(position - destination, Vector3.up);
            float distanceToRival = away.magnitude;
            bool visible = !pulseStage.BlocksSegment(bot.Chest, brain.Target.Chest);
            if (visible && distanceToRival > .1f && distanceToRival < 12f)
            {
                Vector3 side = Vector3.Cross(Vector3.up, away / distanceToRival) * (bot.Slot == 2 ? -1 : 1);
                Vector3 strafe = pulseStage.ClampToFloor(position + side * 3 + away.normalized * (distanceToRival < 5 ? 2 : 0));
                if (pulseStage.BlocksWalk(position, strafe))
                    strafe = pulseStage.ClampToFloor(position - side * 3);
                brain.Waypoint = pulseStage.BlocksWalk(position, strafe) ? position : strafe;
            }
            else brain.Waypoint = FindPulseWaypoint(position, destination);
        }

        private bool TryPulseCover(Vector3 position, Vector3 threat, out Vector3 cover)
        {
            cover = position;
            if (pulseStage.BlocksSegment(position + Vector3.up * 1.16f, threat)) return true;
            float best = 13 * 13;
            bool found = false;
            foreach (var candidate in pulseStage.Waypoints)
            {
                float cost = (candidate - position).sqrMagnitude;
                if (cost >= best || !pulseStage.BlocksSegment(candidate + Vector3.up * 1.16f, threat)) continue;
                if (pulseStage.BlocksWalk(position, candidate)) continue;
                best = cost;
                cover = candidate;
                found = true;
            }
            return found;
        }

        private Vector3 FindPulseWaypoint(Vector3 start, Vector3 destination)
        {
            if (!pulseStage.BlocksWalk(start, destination)) return destination;
            Vector3[] marks = pulseStage.Waypoints;
            for (int i = 0; i < marks.Length; i++)
            {
                pulseVisited[i] = false;
                pulseFirstStep[i] = i;
                pulsePathCosts[i] = pulseStage.BlocksWalk(start, marks[i]) ? float.PositiveInfinity : Vector3.Distance(start, marks[i]);
            }

            int result = -1;
            float best = float.PositiveInfinity;
            for (int pass = 0; pass < marks.Length; pass++)
            {
                int from = -1;
                float nextCost = float.PositiveInfinity;
                for (int i = 0; i < marks.Length; i++)
                    if (!pulseVisited[i] && pulsePathCosts[i] < nextCost)
                    { from = i; nextCost = pulsePathCosts[i]; }
                if (from < 0 || nextCost >= best) break;
                pulseVisited[from] = true;
                float total = nextCost + Vector3.Distance(marks[from], destination);
                if (total < best && !pulseStage.BlocksWalk(marks[from], destination))
                { result = pulseFirstStep[from]; best = total; }

                for (int to = 0; to < marks.Length; to++)
                {
                    if (pulseVisited[to] || !pulseWalkGraph[from, to]) continue;
                    float cost = nextCost + Vector3.Distance(marks[from], marks[to]);
                    if (cost >= pulsePathCosts[to]) continue;
                    pulsePathCosts[to] = cost;
                    pulseFirstStep[to] = pulseFirstStep[from];
                }
            }
            return result >= 0 ? marks[result] : start;
        }
    }
}
