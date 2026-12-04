using System.Numerics;

namespace Montgisard;

public class CombatSystem
{
    private readonly Random _rng;
    private readonly List<Agent> _neighbors = new(32);

    public CombatSystem(int seed)
    {
        _rng = new Random(seed + 777);
    }

    public void Update(List<Agent> agents, SpatialGrid grid, List<BattleEvent> events, ScenarioConfig config, float dt)
    {
        for (int i = 0; i < agents.Count; i++)
        {
            var attacker = agents[i];
            if (!attacker.IsAlive || attacker.IsRouting || attacker.Stats.BaseImpact <= 0f) continue;

            if (attacker.AttackTimer > 0f)
            {
                attacker.AttackTimer -= dt;
                continue;
            }

            // Таранный прорыв тяжёлой конницы: сносит копьём и массой коня до 3 врагов на пути
            if (attacker.IsHeavyCavalry && attacker.ChargeMomentum > 0.3f)
            {
                grid.QueryRadius(attacker.Position, 14f, _neighbors);
                int hits = 0;
                for (int j = 0; j < _neighbors.Count && hits < 3; j++)
                {
                    var victim = _neighbors[j];
                    if (victim.Faction == attacker.Faction || !victim.IsAlive) continue;

                    ResolveStrike(attacker, victim, events, config);
                    hits++;
                }

                if (hits > 0)
                {
                    attacker.AttackTimer = 0.35f;
                    continue;
                }
            }

            // Обычный ближний / дистанционный бой по ближайшей цели
            grid.QueryRadius(attacker.Position, attacker.Stats.AttackRange, _neighbors);

            Agent? target = FindClosestEnemy(attacker, _neighbors);
            if (target == null) continue;

            ResolveStrike(attacker, target, events, config);
            attacker.AttackTimer = attacker.Stats.AttackCooldown * (0.85f + (float)_rng.NextDouble() * 0.3f);
        }
    }

    private static Agent? FindClosestEnemy(Agent attacker, List<Agent> candidates)
    {
        Agent? closest = null;
        float bestDistSq = float.MaxValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            if (c.Faction == attacker.Faction || !c.IsAlive) continue;

            float dSq = Vector2.DistanceSquared(attacker.Position, c.Position);
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                closest = c;
            }
        }

        return closest;
    }

    private void ResolveStrike(Agent attacker, Agent target, List<BattleEvent> events, ScenarioConfig config)
    {
        float speedRatio = Math.Clamp(attacker.Velocity.Length() / MathF.Max(1f, attacker.Stats.BaseSpeed), 0f, 1.5f);
        float chargeFactor = 1f + MathF.Max(0f, speedRatio - 0.45f) * (attacker.Stats.ChargeMultiplier - 1f);

        bool isCritical = _rng.NextDouble() < 0.10;
        float effectiveArmor = isCritical
            ? target.Stats.ArmorProtection * 0.25f
            : target.Stats.ArmorProtection * (1f - attacker.Stats.WeaponPenetration);

        float damage = attacker.Stats.BaseImpact * chargeFactor * (1f - effectiveArmor);

        bool wasAlive = target.IsAlive;
        target.CurrentHp -= damage;

        float resilience = target.Faction == Faction.Crusaders
            ? MathF.Max(0.15f, config.CrusaderMoraleResilience)
            : MathF.Max(0.15f, config.AyyubidMoraleResilience);

        target.CurrentMorale -= (damage * 0.35f) / resilience;

        if (wasAlive && !target.IsAlive)
        {
            target.CauseOfDeath = DeathCause.Combat;
            switch (target.Type)
            {
                case UnitType.BaldwinIV:
                    events.Add(new BattleEvent
                    {
                        WorldPosition = target.Position,
                        Message = "КОРОЛЬ БАЛДУИН IV ПАЛ В БОЮ!",
                        Type = BattleEventType.LeaderKilled
                    });
                    break;

                case UnitType.Saladin:
                    events.Add(new BattleEvent
                    {
                        WorldPosition = target.Position,
                        Message = "СУЛТАН САЛАДИН ПОГИБ!",
                        Type = BattleEventType.LeaderKilled
                    });
                    break;
            }
        }
    }
}
