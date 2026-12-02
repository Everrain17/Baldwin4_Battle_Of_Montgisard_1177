using System.Collections.Concurrent;
using System.Numerics;

namespace Montgisard;

public class VisionSystem
{
    private readonly ThreadLocal<List<Agent>> _threadNeighbors = new(() => new List<Agent>(64));
    private int _frameCounter;

    public void Update(List<Agent> agents, Agent saladin, SpatialGrid grid, TerrainMap terrain)
    {
        bool isPursuitPhase = saladin.IsRouting || !saladin.IsAlive;
        int count = agents.Count;
        bool updateFogOfWar = (_frameCounter++ % 5) == 0; // Туман войны обновляем раз в 5 тиков (12 раз/сек — глазу незаметно, а быстрее в 5 раз!)

        // 1. Быстрый сброс кэша сенсоров
        Parallel.For(0, count, i =>
        {
            var a = agents[i];
            if (updateFogOfWar)
            {
                a.IsVisibleToCrusaders = a.Faction == Faction.Crusaders;
                a.IsVisibleToAyyubids = a.Faction == Faction.Ayyubids;
            }

            a.CachedNearestEnemy = null;
            a.CachedNearestEnemyDistSq = float.MaxValue;
            a.CachedSeparation = Vector2.Zero;
            a.CachedRoutingAllies = 0;
            a.CachedEnemiesNearby = 0;
            a.CachedHeardAlert = false;
            a.CachedAlertPos = Vector2.Zero;
            a.CachedCrowdMass = 0f;
            a.CachedHasHeavyObstacle = false;
        });

        // 2. Ультрабыстрый ближний скан (строго радиус 45px — всего ~20 соседей вместо 4000!)
        var rangePartitioner = Partitioner.Create(0, count, 512);

        Parallel.ForEach(rangePartitioner, range =>
        {
            var neighbors = _threadNeighbors.Value!;

            for (int i = range.Item1; i < range.Item2; i++)
            {
                var observer = agents[i];
                if (!observer.IsAlive) continue;

                // Запрашиваем ТОЛЬКО ближний радиус 45px!
                grid.QueryRadius(observer.Position, 45f, neighbors);

                Vector2 sep = Vector2.Zero;
                Agent? nearestEnemy = null;
                float bestEnemyDistSq = float.MaxValue;
                int routingAllies = 0;
                int enemiesNearby = 0;
                bool heardAlert = false;
                Vector2 alertPos = Vector2.Zero;
                float crowdMass = 0f;
                bool hasHeavyObstacle = false;

                bool isCrusaderObserver = observer.Faction == Faction.Crusaders;

                for (int j = 0; j < neighbors.Count; j++)
                {
                    var other = neighbors[j];
                    if (other.Id == observer.Id || !other.IsAlive) continue;

                    Vector2 diff = observer.Position - other.Position;
                    float distSq = diff.LengthSquared();
                    if (distSq > 45f * 45f) continue;

                    if (other.Faction == observer.Faction)
                    {
                        if (distSq > 0.001f && distSq < 49f)
                            sep += Vector2.Normalize(diff) * (7f - MathF.Sqrt(distSq));

                        if (!observer.IsAlerted && other.IsAlerted)
                        {
                            heardAlert = true;
                            alertPos = other.LastKnownEnemyPos != Vector2.Zero
                                ? other.LastKnownEnemyPos
                                : other.Position;
                        }

                        if (distSq <= 34f * 34f && other.Type != UnitType.BaggageTrain && other.IsRouting)
                            routingAllies++;

                        if (distSq <= 10.5f * 10.5f)
                        {
                            if (other.IsHeavyCavalry || other.Type == UnitType.BaggageTrain)
                            {
                                crowdMass += 3.5f;
                                hasHeavyObstacle = true;
                            }
                            else
                            {
                                crowdMass += 1.0f;
                            }
                        }
                    }
                    else
                    {
                        if (isCrusaderObserver) other.IsVisibleToCrusaders = true;
                        else other.IsVisibleToAyyubids = true;

                        if (distSq <= 34f * 34f && other.Type != UnitType.BaggageTrain && !other.IsRouting)
                            enemiesNearby++;

                        if (isPursuitPhase && isCrusaderObserver && other.Position.X < observer.Position.X - 20f)
                            continue;

                        if (distSq < bestEnemyDistSq)
                        {
                            bestEnemyDistSq = distSq;
                            nearestEnemy = other;
                        }
                    }
                }

                observer.CachedNearestEnemy = nearestEnemy;
                observer.CachedNearestEnemyDistSq = bestEnemyDistSq;
                observer.CachedSeparation = sep;
                observer.CachedRoutingAllies = routingAllies;
                observer.CachedEnemiesNearby = enemiesNearby;
                observer.CachedHeardAlert = heardAlert;
                observer.CachedAlertPos = alertPos;
                observer.CachedCrowdMass = crowdMass;
                observer.CachedHasHeavyObstacle = hasHeavyObstacle;

                // 3. Дальний обзор (туман войны) — только раз в 5 тиков и только для каждого 4-го разведчика/бойца!
                if (updateFogOfWar && (i & 3) == 0)
                {
                    float visionRadius = terrain.GetVisionRadius(observer.Position);
                    float visionRadiusSq = visionRadius * visionRadius;
                    grid.QueryRadius(observer.Position, visionRadius, neighbors);

                    for (int j = 0; j < neighbors.Count; j++)
                    {
                        var other = neighbors[j];
                        if (other.Faction == observer.Faction || !other.IsAlive) continue;

                        if (Vector2.DistanceSquared(observer.Position, other.Position) <= visionRadiusSq)
                        {
                            if (isCrusaderObserver) other.IsVisibleToCrusaders = true;
                            else other.IsVisibleToAyyubids = true;
                        }
                    }
                }
            }
        });
    }
}
