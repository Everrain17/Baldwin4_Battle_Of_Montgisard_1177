using System.Numerics;

namespace Montgisard;

public static class ArmySpawner
{
    public static (List<Agent> AllAgents, Agent Baldwin, Agent Saladin) Spawn(ScenarioConfig config)
    {
        var rng = new Random(config.RandomSeed);
        var agents = new List<Agent>(30000);
        int nextId = 0;

        // =========================================================================
        // 1. АРМИЯ КРЕСТОНОСЦЕВ (на северном берегу, спуск с холма Y = -120)
        // =========================================================================

        var baldwin = CreateAgent(nextId++, UnitType.BaldwinIV, new Vector2(-435f, -120f), 0f);
        agents.Add(baldwin);

        // Лейб-эскадрон «Жаждущие благословенной смерти» — кольцо вокруг короля
        for (int i = 0; i < config.BlessedDeathCount; i++)
        {
            double angle = (Math.PI * 2 * i) / Math.Max(1, config.BlessedDeathCount);
            float r = 18f + (float)rng.NextDouble() * 26f;
            Vector2 pos = baldwin.Position + new Vector2(MathF.Cos((float)angle) * r, MathF.Sin((float)angle) * r);
            agents.Add(CreateAgent(nextId++, UnitType.BlessedDeathGuard, pos, 0f));
        }

        // Тамплиеры — на острие клина
        SpawnWedge(agents, ref nextId, rng, UnitType.TemplarKnight, config.TemplarCount,
            tipX: -355f, centerY: -120f, spreadY: 110f, depthX: 80f, delay: 0f);

        // Госпитальеры
        SpawnWedge(agents, ref nextId, rng, UnitType.HospitallerKnight, config.HospitallerCount,
            tipX: -380f, centerY: -120f, spreadY: 140f, depthX: 90f, delay: 0f);

        // Светские рыцари Иерусалима и Ибелина (было spreadY: 200f -> ставим 165f)
        SpawnWedge(agents, ref nextId, rng, UnitType.SecularKnight, config.SecularKnightsCount,
            tipX: -400f, centerY: -120f, spreadY: 165f, depthX: 130f, delay: 0f);

        // Туркополы на флангах (было 200f + 120f -> ставим 165f + 85f, макс Y = +130, строго выше реки)
        for (int i = 0; i < config.TurcopolesCount; i++)
        {
            float side = (i % 2 == 0) ? 1f : -1f;
            float y = -120f + side * (165f + (float)rng.NextDouble() * 85f);
            float x = -430f - (float)rng.NextDouble() * 150f;
            agents.Add(CreateAgent(nextId++, UnitType.Turcopole, new Vector2(x, y), 0f));
        }

        // Пехота крестоносцев во втором эшелоне (было 260f -> ставим 210f, макс Y = +90)
        for (int i = 0; i < config.CrusaderInfantryCount; i++)
        {
            float y = -120f + (float)(rng.NextDouble() * 2 - 1) * 210f;
            float x = -560f - (float)rng.NextDouble() * 220f;
            agents.Add(CreateAgent(nextId++, UnitType.CrusaderInfantry, new Vector2(x, y), 0f));
        }


        // =========================================================================
        // 2. АРМИЯ САЛАДИНА (штаб и гвардия перешли реку, остальная колонна тянется с юга)
        // =========================================================================

        // Саладин и штаб уже перешли реку на северный берег (Y = -90)
        var saladin = CreateAgent(nextId++, UnitType.Saladin, new Vector2(260f, -90f), 1.2f);
        agents.Add(saladin);

        // Личная гвардия Саладина на северном берегу вокруг султана
        for (int i = 0; i < config.SaladinBodyguardCount; i++)
        {
            double angle = rng.NextDouble() * Math.PI * 2;
            float r = 14f + (float)rng.NextDouble() * 125f;
            Vector2 pos = saladin.Position + new Vector2(MathF.Cos((float)angle) * r, MathF.Sin((float)angle) * r);
            agents.Add(CreateAgent(nextId++, UnitType.SaladinBodyguard, pos, 1.2f));
        }

        // Профессиональные мамлюки: часть перешла с Саладином, часть переходит реку
        for (int i = 0; i < config.MamlukCavCount; i++)
        {
            float y = -550f + (float)rng.NextDouble() * 1100f; // От -550 (север) до +550 (юг за рекой)
            float x = 140f + (float)rng.NextDouble() * 220f;
            float delay = MathF.Abs(y - saladin.Position.Y) * 0.004f * config.CommandDelaySeconds;
            agents.Add(CreateAgent(nextId++, UnitType.MamlukHeavyCav, new Vector2(x, y), delay));
        }

        // Застрельщики и лёгкая конница (в авангарде на севере и на южном берегу)
        for (int i = 0; i < config.AyyubidSkirmishersCount; i++)
        {
            float y = -850f + (float)rng.NextDouble() * 1900f;
            float x = 80f + (float)rng.NextDouble() * 320f;
            float delay = 0.8f + MathF.Abs(y - saladin.Position.Y) * 0.004f * config.CommandDelaySeconds;
            agents.Add(CreateAgent(nextId++, UnitType.AyyubidSkirmisher, new Vector2(x, y), delay));
        }

        // Основная пехота (большая часть ещё переходит реку Y = 160..300 и идёт по южному берегу)
        for (int i = 0; i < config.AyyubidInfantryCount; i++)
        {
            float y = -450f + (float)rng.NextDouble() * 1550f; // Основная масса от -450 до +1100
            float x = 70f + (float)rng.NextDouble() * 240f;
            float delay = 1.2f + MathF.Abs(y - saladin.Position.Y) * 0.004f * config.CommandDelaySeconds;
            agents.Add(CreateAgent(nextId++, UnitType.AyyubidInfantry, new Vector2(x, y), delay));
        }

        // Обоз застрял прямо в русле реки на переправе (Y = 225..365)
        for (int i = 0; i < config.BaggageTrainCount; i++)
        {
            float y = 225f + (float)rng.NextDouble() * 140f;
            float x = 80f + (float)rng.NextDouble() * 240f;
            agents.Add(CreateAgent(nextId++, UnitType.BaggageTrain, new Vector2(x, y), 2.0f));
        }


        return (agents, baldwin, saladin);
    }

    private static void SpawnWedge(List<Agent> agents, ref int nextId, Random rng,
        UnitType type, int count, float tipX, float centerY, float spreadY, float depthX, float delay)
    {
        for (int i = 0; i < count; i++)
        {
            float offsetY = (float)(rng.NextDouble() * 2 - 1) * spreadY;
            float wedgeBackOffset = MathF.Abs(offsetY) * 0.45f;
            float x = tipX - wedgeBackOffset - (float)rng.NextDouble() * depthX;
            agents.Add(CreateAgent(nextId++, type, new Vector2(x, centerY + offsetY), delay));
        }
    }

    private static Agent CreateAgent(int id, UnitType type, Vector2 pos, float reactionDelay)
    {
        var stats = UnitDatabase.GetStats(type);
        return new Agent
        {
            Id = id,
            Faction = stats.Faction,
            Type = type,
            Stats = stats,
            Position = pos,
            CurrentHp = stats.MaxHp,
            CurrentMorale = stats.BaseMorale,
            ReactionTimer = reactionDelay
        };
    }
}
