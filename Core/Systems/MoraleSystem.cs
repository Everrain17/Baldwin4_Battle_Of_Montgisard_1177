using System.Collections.Concurrent;
using System.Numerics;

namespace Montgisard;

public class MoraleSystem
{
    private const float BaldwinAuraRadius = 160f; // Компактное кольцо вокруг короля
    private const float SaladinAuraRadius = 185f; // Кольцо личной гвардии вокруг Саладина
    private const float BattleCryRadius = 220f;
    private float _battleCryTimer = 2.0f;
    private readonly List<Agent> _cryBuffer = new(256);

    public void Update(List<Agent> agents, Agent baldwin, Agent saladin,
        SpatialGrid grid, List<BattleEvent> events, ScenarioConfig config, float dt)
    {
        bool baldwinAlive = baldwin.IsAlive;
        bool saladinAlive = saladin.IsAlive;
        bool saladinDefeated = !saladinAlive || saladin.IsRouting;

        _battleCryTimer -= dt;
        if (baldwinAlive && !baldwin.IsRouting && !saladinDefeated && _battleCryTimer <= 0f)
        {
            TriggerBattleCry(baldwin, grid, events);
            _battleCryTimer = 8.5f;
        }

        bool saladinJustRouted = false;
        Vector2 saladinPosSnapshot = saladin.Position;

        // Считаем, сколько живых гвардейцев осталось рядом с Саладином (в радиусе 55px)
        int saladinGuardsClose = 0;
        if (saladinAlive && !saladin.IsRouting)
        {
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a.IsAlive && a.Type == UnitType.SaladinBodyguard &&
                    Vector2.DistanceSquared(a.Position, saladin.Position) <= 55f * 55f)
                {
                    saladinGuardsClose++;
                }
            }
        }

        var partitioner = Partitioner.Create(0, agents.Count, 512);
        Parallel.ForEach(partitioner, range =>
        {
            for (int i = range.Item1; i < range.Item2; i++)
            {
                var agent = agents[i];
                if (!agent.IsAlive) continue;

                if (agent.Type == UnitType.BaggageTrain) continue;
                if (!agent.IsAlerted) continue;

                if (agent.Faction == Faction.Crusaders && saladinDefeated)
                {
                    agent.IsRouting = false;
                    agent.CurrentMorale = 100f;
                    continue;
                }
                // Рыцарский кодекс чести: король, его гвардия, орденские и светские рыцари не бегут с поля боя, пока жив Балдуин IV!
                if (baldwinAlive && agent.Type is UnitType.BaldwinIV or UnitType.BlessedDeathGuard
                    or UnitType.TemplarKnight or UnitType.HospitallerKnight or UnitType.SecularKnight)
                {
                    agent.IsRouting = false;
                    agent.CurrentMorale = 100f;
                    continue;
                }

                if (agent.IsRouting) continue;
                if (agent.Stats.PanicResistance <= 0.001f) continue;

                int routingAllies = agent.CachedRoutingAllies;
                int enemiesNearby = agent.CachedEnemiesNearby;

                if (enemiesNearby == 0 && routingAllies == 0 && (!saladinDefeated || agent.Faction == Faction.Crusaders))
                    continue;

                float panicLoss = (routingAllies * 7.5f + MathF.Max(0, enemiesNearby - 2) * 2.8f) * dt;

                if (agent.Faction == Faction.Crusaders && !baldwinAlive)
                    panicLoss += 16f * dt;
                else if (agent.Faction == Faction.Ayyubids && saladinDefeated)
                    panicLoss += 18f * dt;

                // Аура стойкости Балдуина IV (160px)
                if (agent.Faction == Faction.Crusaders && baldwinAlive &&
                    Vector2.DistanceSquared(agent.Position, baldwin.Position) <= BaldwinAuraRadius * BaldwinAuraRadius)
                {
                    panicLoss *= enemiesNearby >= 8 ? 0.70f : 0.30f;
                }

                // Личная гвардия Саладина (SaladinBodyguard) стоит насмерть, пока султан в строю
                if (agent.Faction == Faction.Ayyubids && saladinAlive && !saladin.IsRouting &&
                    Vector2.DistanceSquared(agent.Position, saladin.Position) <= SaladinAuraRadius * SaladinAuraRadius)
                {
                    panicLoss *= agent.Type == UnitType.SaladinBodyguard ? 0.05f : 0.35f;
                }

                float factionResilience = agent.Faction == Faction.Crusaders
                    ? MathF.Max(0.1f, config.CrusaderMoraleResilience)
                    : MathF.Max(0.1f, config.AyyubidMoraleResilience);

                agent.CurrentMorale -= (panicLoss * agent.Stats.PanicResistance) / factionResilience;


                if (agent.Type == UnitType.Saladin)
                {
                    // Султан бежит только если гвардия вокруг прорвана (осталось < 8 гвардейцев вплотную и рядом >= 10 врагов) или тяжёлое ранение
                    if (agent.CurrentHp < agent.Stats.MaxHp * 0.45f || (enemiesNearby >= 10 && saladinGuardsClose < 8))
                    {
                        agent.IsRouting = true;
                        saladinJustRouted = true;
                    }
                }
                else if (agent.CurrentMorale <= 15f)
                {
                    agent.IsRouting = true;
                }
            }
        });

        if (saladinJustRouted)
        {
            events.Add(new BattleEvent
            {
                WorldPosition = saladinPosSnapshot,
                Message = "Саладин отступает с поля боя!",
                Type = BattleEventType.LeaderRouting
            });
        }
    }

    private void TriggerBattleCry(Agent baldwin, SpatialGrid grid, List<BattleEvent> events)
    {
        grid.QueryRadius(baldwin.Position, BattleCryRadius, _cryBuffer);

        int buffedCount = 0;
        for (int i = 0; i < _cryBuffer.Count; i++)
        {
            var ally = _cryBuffer[i];
            if (ally.Faction == Faction.Crusaders && !ally.IsRouting)
            {
                ally.CurrentMorale = MathF.Min(100f, ally.CurrentMorale + 25f);
                buffedCount++;
            }
        }

        if (buffedCount > 0)
        {
            events.Add(new BattleEvent
            {
                WorldPosition = baldwin.Position,
                Message = "За Иерусалим! (+25 к стойкости)",
                Type = BattleEventType.BaldwinBattleCry
            });
        }
    }
}
