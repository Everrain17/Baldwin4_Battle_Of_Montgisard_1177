using System.Collections.Concurrent;
using System.Numerics;

namespace Montgisard;

public class MovementSystem
{
    private readonly ThreadLocal<List<Agent>> _threadChargeBuffer = new(() => new List<Agent>(32));

    public void Update(List<Agent> agents, Agent baldwin, Agent saladin,
        SpatialGrid grid, TerrainMap terrain, ScenarioConfig config, float elapsedTime, float dt)

    {
        bool isCrusaderVictory = saladin.IsRouting || !saladin.IsAlive;
        bool isAyyubidVictory = !baldwin.IsAlive || baldwin.IsRouting;

        bool isCrusaderPostBattle = isCrusaderVictory && elapsedTime >= 30.0f;
        bool isCrusaderMarching = isCrusaderVictory && elapsedTime >= 38.0f;

        bool isAyyubidPostBattle = isAyyubidVictory && !isCrusaderVictory;

        int count = agents.Count;
        var partitioner = Partitioner.Create(0, count, 512);

        // 1. Параллельный расчёт новых скоростей и позиций (каждый поток пишет ТОЛЬКО в своего агента!)
        Parallel.ForEach(partitioner, range =>
        {
            for (int i = range.Item1; i < range.Item2; i++)
            {
                var agent = agents[i];
                if (!agent.IsAlive) continue;

                agent.NextPosition = agent.Position;
                agent.NextVelocity = agent.Velocity;

                if (agent.Faction == Faction.Crusaders)
                    agent.IsAlerted = true;

                Vector2 separation = agent.CachedSeparation;
                Agent? nearestEnemy = agent.CachedNearestEnemy;
                float bestDistSq = agent.CachedNearestEnemyDistSq;

                // 1. Проверка обнаружения врага или сигнала тревоги
                if (!agent.IsAlerted)
                {
                    if (nearestEnemy != null)
                    {
                        agent.IsAlerted = true;
                        agent.LastKnownEnemyPos = nearestEnemy.Position;
                        agent.ReactionTimer = 0.5f;
                    }
                    else if (agent.CachedHeardAlert)
                    {
                        agent.IsAlerted = true;
                        agent.LastKnownEnemyPos = agent.CachedAlertPos;
                        agent.ReactionTimer = config.CommandDelaySeconds; // Было 1.4f — теперь управляется ползунком!
                    }

                }
                else if (nearestEnemy != null)
                {
                    agent.LastKnownEnemyPos = nearestEnemy.Position;
                }

                // 2. Походный марш колонны Саладина на север до сигнала тревоги
                if (!agent.IsAlerted)
                {
                    Vector2 marchDir = new(0f, -1f);
                    float mult = terrain.GetSpeedMultiplier(agent.Position, marchDir);
                    agent.NextVelocity = marchDir * agent.Stats.BaseSpeed * 0.35f * mult;
                    agent.NextPosition = agent.Position + agent.NextVelocity * dt;
                    continue;
                }

                // 3. Замешательство и разворот строя после получения тревоги
                if (agent.ReactionTimer > 0f)
                {
                    agent.ReactionTimer -= dt;
                    agent.NextVelocity = agent.Velocity * 0.85f;
                    agent.NextPosition = agent.Position + agent.NextVelocity * dt;
                    continue;
                }

                // 4. Бегство в панике (из глубокой воды выкарабкиваемся на ближайший берег)
                if (agent.IsRouting)
                {
                    Vector2 fleeDir = agent.Faction == Faction.Crusaders ? new Vector2(-1f, 0f) : new Vector2(1f, 0f);

                    if (terrain.GetWaterZone(agent.Position) == TerrainMap.WaterZone.DeepRiver)
                    {
                        float curveOffset = MathF.Sin(agent.Position.X * 0.004f) * 32f + MathF.Cos(agent.Position.X * 0.011f) * 10f;
                        float riverMidY = (terrain.RiverYMin + terrain.RiverYMax) * 0.5f + curveOffset;
                        float bankDirY = agent.Position.Y < riverMidY ? -1.4f : 1.4f;
                        fleeDir = new Vector2(0.5f * fleeDir.X, bankDirY);
                    }

                    Vector2 desiredFlee = Vector2.Normalize(fleeDir + separation * 0.15f);
                    float speedMult = terrain.GetSpeedMultiplier(agent.Position, desiredFlee);
                    agent.NextVelocity = desiredFlee * agent.Stats.BaseSpeed * 1.25f * speedMult;
                    agent.NextPosition = agent.Position + agent.NextVelocity * dt;
                    continue;
                }

                // 5A. Победный сбор и марш крестоносцев на Рамлу после 17:45
                if (isCrusaderPostBattle && agent.Faction == Faction.Crusaders)
                {
                    float marchProgressY = isCrusaderMarching ? (elapsedTime - 38.0f) * 28f : 0f;
                    Vector2 slotPos = GetCrusaderColumnSlot(agent, terrain, marchProgressY);
                    MoveInColumn(agent, slotPos, separation, terrain, isCrusaderMarching, dt);
                    continue;
                }

                // 5B. Зеркальный победный марш армии Саладина на Рамлу (если Балдуин IV разбит)
                if (isAyyubidPostBattle && agent.Faction == Faction.Ayyubids)
                {
                    float marchProgressY = elapsedTime * 24f;
                    Vector2 slotPos = GetAyyubidColumnSlot(agent, terrain, marchProgressY);
                    MoveInColumn(agent, slotPos, separation, terrain, true, dt);
                    continue;
                }

                // 6. Накопление и расход кинетического импульса тарана (ChargeMomentum)
                float speedRatio = agent.Velocity.Length() / MathF.Max(1f, agent.Stats.BaseSpeed);
                if (agent.IsHeavyCavalry && speedRatio > 0.75f)
                    agent.ChargeMomentum = MathF.Min(1.5f, agent.ChargeMomentum + dt * 0.9f);
                else
                    agent.ChargeMomentum = MathF.Max(0f, agent.ChargeMomentum - dt * 0.6f);

                // 7. Остановка для ближнего боя
                bool isPiercingCharge = agent.IsHeavyCavalry && agent.ChargeMomentum > 0.25f;
                float attackRangeSq = agent.Stats.AttackRange * agent.Stats.AttackRange;
                if (!isPiercingCharge && nearestEnemy != null && bestDistSq <= attackRangeSq)
                {
                    agent.NextVelocity = agent.Velocity * 0.65f;
                    continue;
                }

                // 8. Выбор вектора движения во время сражения и преследования
                Vector2 targetPos = GetTacticalTarget(agent, nearestEnemy, baldwin, saladin, isPiercingCharge, isCrusaderVictory);

                Vector2 moveDir = targetPos - agent.Position;
                if (moveDir.LengthSquared() > 1f)
                    moveDir = Vector2.Normalize(moveDir);

                float sepWeight = isPiercingCharge ? 0.06f : 0.25f;
                Vector2 steering = moveDir + separation * sepWeight;
                if (steering.LengthSquared() > 0.001f)
                    steering = Vector2.Normalize(steering);

                float terrainMult = terrain.GetSpeedMultiplier(agent.Position, steering);
                Vector2 desiredVelocity = steering * agent.Stats.BaseSpeed * terrainMult;

                float accelRate = desiredVelocity.LengthSquared() > agent.Velocity.LengthSquared() ? 5.5f : 1.8f;
                Vector2 newVel = Vector2.Lerp(agent.Velocity, desiredVelocity, MathF.Min(1f, dt * accelRate));

                Vector2 nextPos = agent.Position + newVel * dt;
                if (!agent.IsRouting && terrain.GetWaterZone(nextPos) == TerrainMap.WaterZone.DeepRiver)
                {
                    newVel.Y = 0f;
                    nextPos = agent.Position + newVel * dt;
                }

                agent.NextVelocity = newVel;
                agent.NextPosition = nextPos;
            }
        });

        // 2. Детерминированный таранный толчок тяжёлой конницы (последовательно по индексам — 0.02 мс, без гонок потоков!)
        var chargeNeighbors = _threadChargeBuffer.Value!;
        for (int i = 0; i < count; i++)
        {
            var agent = agents[i];
            if (!agent.IsAlive || !agent.IsHeavyCavalry || agent.ChargeMomentum <= 0.25f) continue;
            if (agent.CachedNearestEnemy == null || agent.CachedNearestEnemyDistSq >= 18f * 18f) continue;

            grid.QueryRadius(agent.Position, 18f, chargeNeighbors);
            for (int j = 0; j < chargeNeighbors.Count; j++)
            {
                var victim = chargeNeighbors[j];
                if (victim.Faction == agent.Faction || !victim.IsAlive) continue;

                Vector2 push = victim.Position - agent.Position;
                float dSq = push.LengthSquared();
                if (dSq > 0.01f && dSq < 18f * 18f)
                {
                    Vector2 pushDir = Vector2.Normalize(push);
                    float massResist = victim.IsHeavyCavalry ? 0.35f : 1.0f;
                    victim.NextPosition += pushDir * (14f * massResist * dt * 10f);
                    victim.CurrentMorale -= 8f * dt;
                    agent.ChargeMomentum -= (victim.IsHeavyCavalry ? 0.28f : 0.06f) * dt * 8f;
                }
            }
        }

        // 3. Детерминированный коммит новых позиций и скоростей
        for (int i = 0; i < count; i++)
        {
            var a = agents[i];
            if (!a.IsAlive) continue;
            a.Position = a.NextPosition;
            a.Velocity = a.NextVelocity;
        }
    }

    private static void MoveInColumn(Agent agent, Vector2 slotPos, Vector2 separation,
    TerrainMap terrain, bool isMarching, float dt)
    {
        Vector2 toSlot = slotPos - agent.Position;
        float distToSlot = toSlot.Length();

        if (distToSlot > 3f)
        {
            Vector2 dir = toSlot / distToSlot;
            Vector2 steer = Vector2.Normalize(dir + separation * 0.20f);

            float moveSpeed = isMarching
                ? (distToSlot > 25f ? agent.Stats.BaseSpeed * 0.85f : 32f)
                : agent.Stats.BaseSpeed * 0.85f;

            Vector2 nextColumnPos = agent.Position + steer * moveSpeed * dt;
            bool alreadyInDeep = terrain.GetWaterZone(agent.Position) == TerrainMap.WaterZone.DeepRiver;
            bool nextInDeep = terrain.GetWaterZone(nextColumnPos) == TerrainMap.WaterZone.DeepRiver;

            // Если боец уже стоит в глубокой воде — разрешаем ему выйти на берег; с берега в глубину не пускаем
            if (alreadyInDeep || !nextInDeep)
            {
                agent.NextVelocity = steer * moveSpeed;
                agent.NextPosition = nextColumnPos;
            }
        }
        else
        {
            agent.NextVelocity = agent.Velocity * 0.5f;
        }
    }

    private static Vector2 GetCrusaderColumnSlot(Agent agent, TerrainMap terrain, float marchProgressY)
    {
        int col = agent.Id % 16;
        float laneOffsetX = (col - 7.5f) * 4.8f;
        float baseSectionY = agent.Type switch
        {
            UnitType.Turcopole => -290f - (agent.Id % 18) * 4.2f,
            UnitType.BaldwinIV => -215f,
            UnitType.BlessedDeathGuard => -215f + ((agent.Id % 7) - 3) * 5f,
            UnitType.TemplarKnight => -175f + (agent.Id % 12) * 4.5f,
            UnitType.HospitallerKnight => -120f + (agent.Id % 12) * 4.5f,
            UnitType.SecularKnight => -65f + (agent.Id % 24) * 4.5f,
            _ => 45f + (agent.Id % 30) * 4.5f
        };
        const float maxMarchY = 1330f; // Балдуин IV заходит на площадь Рамлы (Y = -1545f)
        float clampedMarchY = MathF.Min(marchProgressY, maxMarchY);
        float targetY = baseSectionY - clampedMarchY;
        float roadCenterX = (terrain.FordXMin + terrain.FordXMax) * 0.5f + MathF.Sin(targetY * 0.0025f) * 35f;
        return new Vector2(roadCenterX + laneOffsetX, targetY);
    }
    private static Vector2 GetAyyubidColumnSlot(Agent agent, TerrainMap terrain, float marchProgressY)
    {
        int col = agent.Id % 24;
        float laneOffsetX = (col - 11.5f) * 4.6f;
        float baseSectionY = agent.Type switch
        {
            UnitType.AyyubidSkirmisher => -310f - (agent.Id % 22) * 4.0f,
            UnitType.Saladin => -215f,
            UnitType.SaladinBodyguard => -215f + ((agent.Id % 9) - 4) * 4.8f,
            UnitType.MamlukHeavyCav => -160f + (agent.Id % 18) * 4.2f,
            UnitType.BaggageTrain => 180f + (agent.Id % 15) * 6.0f,
            _ => -70f + (agent.Id % 45) * 4.5f
        };
        const float maxMarchY = 1330f;
        float clampedMarchY = MathF.Min(marchProgressY, maxMarchY);
        float targetY = baseSectionY - clampedMarchY;
        float roadCenterX = (terrain.FordXMin + terrain.FordXMax) * 0.5f + MathF.Sin(targetY * 0.0025f) * 35f;
        return new Vector2(roadCenterX + laneOffsetX, targetY);
    }
    private static Vector2 GetTacticalTarget(Agent agent, Agent? nearestEnemy, Agent baldwin, Agent saladin,
    bool isPiercingCharge, bool isPursuitPhase)
    {
        if (agent.Type == UnitType.BlessedDeathGuard && baldwin.IsAlive)
        {
            if (nearestEnemy != null && Vector2.DistanceSquared(nearestEnemy.Position, baldwin.Position) < 110f * 110f)
                return nearestEnemy.Position;
            Vector2 offset = agent.Position - baldwin.Position;
            if (offset.LengthSquared() > 45f * 45f)
                return baldwin.Position + Vector2.Normalize(offset) * 30f;
        }
        if (agent.Type == UnitType.BaldwinIV && isPursuitPhase)
            return agent.Position;
        if (isPursuitPhase && agent.Faction == Faction.Crusaders)
        {
            if (nearestEnemy != null)
                return nearestEnemy.Position;
            return new Vector2(agent.Position.X + 350f, agent.Position.Y);
        }
        if (isPiercingCharge && agent.Faction == Faction.Crusaders)
            return saladin.IsAlive ? saladin.Position : new Vector2(600f, -90f);
        if (nearestEnemy != null)
            return nearestEnemy.Position;
        if (agent.Faction == Faction.Crusaders)
        {
            if (saladin.IsAlive && saladin.IsVisibleToCrusaders)
                return saladin.Position;
            return new Vector2(260f, -90f);
        }
        return agent.LastKnownEnemyPos != Vector2.Zero ? agent.LastKnownEnemyPos : agent.Position;
    }
}