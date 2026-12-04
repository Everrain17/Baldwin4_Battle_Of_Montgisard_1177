using System.Collections.Concurrent;

namespace Montgisard;

public class EnvironmentalHazardSystem
{
    private const float CriticalMassThreshold = 10.5f;

    public void Update(List<Agent> agents, TerrainMap terrain, ScenarioConfig config, float elapsedTime, float dt)
    {
        // После 19:00 (40 сек симуляции) погоня прекратилась, паника спала и остатки армии Саладина уходят без массовой гибели
        if (elapsedTime >= 40.0f)
            return;

        bool isRain = config.Weather == WeatherType.AutumnRain;
        var partitioner = Partitioner.Create(0, agents.Count, 512);

        Parallel.ForEach(partitioner, range =>
        {
            for (int i = range.Item1; i < range.Item2; i++)
            {
                var agent = agents[i];

                if (!agent.IsAlive || !agent.IsRouting)
                    continue;

                if (agent.Type == UnitType.BaggageTrain || agent.IsLeader)
                    continue;

                var waterZone = terrain.GetWaterZone(agent.Position);
                bool inDeepWater = waterZone == TerrainMap.WaterZone.DeepRiver;
                bool inShallowOrBank = waterZone is TerrainMap.WaterZone.StoneFord or TerrainMap.WaterZone.RiverBankSlope;

                float crowdPressureMass = agent.CachedCrowdMass;
                bool hasHeavyObstacle = agent.CachedHasHeavyObstacle;

                // 1. Утопление в глубокой реке при паническом бегстве
                if (inDeepWater)
                {
                    float weightPenalty = 0.8f + agent.Stats.ArmorProtection * 1.5f;
                    float rainMult = isRain ? 1.45f : 1.0f;
                    float crowdPushMult = 1f + MathF.Max(0f, crowdPressureMass - 4f) * 0.20f;
                    float drownDamage = 7.5f * weightPenalty * rainMult * crowdPushMult * dt;

                    agent.CurrentHp -= drownDamage;
                    if (!agent.IsAlive)
                    {
                        agent.CauseOfDeath = DeathCause.Drowning;
                        continue;
                    }
                }

                // 2. Переохлаждение и утомление в зависимости от температуры воздуха и влажности
                float coldFactor = MathF.Max(0f, (16f - config.AmbientTemperatureCelsius) / 8f); // При +8°C = 1.0x, при 0°C = 2.0x, выше +16°C = 0
                if (coldFactor > 0.01f)
                {
                    float coldVulnerability = 1.25f - agent.Stats.ArmorProtection;
                    float wetMult = (isRain || inDeepWater || inShallowOrBank) ? 2.4f : 1.0f;
                    agent.CurrentHp -= 1.85f * coldFactor * coldVulnerability * wetMult * dt;
                    if (!agent.IsAlive) { agent.CauseOfDeath = DeathCause.Hypothermia; continue; }
                }


                // 3. Давка в самых узких местах
                if (crowdPressureMass > CriticalMassThreshold)
                {
                    float excessPressure = crowdPressureMass - CriticalMassThreshold;
                    float bottleneckMult = (inShallowOrBank ? 1.7f : 1.0f) * (hasHeavyObstacle ? 1.8f : 1.0f);
                    float armorMitigation = 1f - (agent.Stats.ArmorProtection * 0.75f);
                    float crushDamage = excessPressure * 0.85f * bottleneckMult * armorMitigation * dt;

                    agent.CurrentHp -= crushDamage;
                    if (!agent.IsAlive)
                    {
                        agent.CauseOfDeath = DeathCause.CrowdCrush;
                    }
                }
            }
        });
    }
}
