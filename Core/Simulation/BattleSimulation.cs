namespace Montgisard;

public class BattleSimulation
{
    public ScenarioConfig Config { get; }
    public TerrainMap Terrain { get; }
    public List<Agent> Agents { get; }
    public Agent Baldwin { get; }
    public Agent Saladin { get; }

    public List<BattleEvent> FrameEvents { get; } = new();
    public BattleOutcome Outcome { get; private set; } = BattleOutcome.InProgress;
    public float ElapsedTime { get; private set; }

    public bool IsHeadless { get; set; } = false;
    private readonly SpatialGrid _grid = new(35f);
    private readonly VisionSystem _visionSystem = new();
    private readonly MoraleSystem _moraleSystem = new();
    private readonly MovementSystem _movementSystem = new();
    private readonly EnvironmentalHazardSystem _hazardSystem = new();
    private readonly CombatSystem _combatSystem;

    public BattleSimulation(ScenarioConfig config)
    {
        Config = config;
        Terrain = new TerrainMap(config);
        _combatSystem = new CombatSystem(config.RandomSeed);

        (Agents, Baldwin, Saladin) = ArmySpawner.Spawn(config);
    }

    public void Step(float dt)
    {
        // Если одна из армий уже добралась до врат Рамлы — симуляция завершена
        if (Outcome is BattleOutcome.CrusadersReachedRamla or BattleOutcome.SaladinReachedRamla)
            return;

        FrameEvents.Clear();
        ElapsedTime += dt;

        // 1. Обновляем пространственную сетку
        _grid.Clear();
        for (int i = 0; i < Agents.Count; i++)
        {
            if (Agents[i].IsAlive)
                _grid.Insert(Agents[i]);
        }

        // 2. Единый многопоточный проход сенсоров и тумана войны по всем ядрам CPU
        _visionSystem.Update(Agents, Saladin, _grid, Terrain);


        // 3. Многопоточный расчёт морали, движения (с двойной буферизацией) и стихии
        _moraleSystem.Update(Agents, Baldwin, Saladin, _grid, FrameEvents, dt);
        _movementSystem.Update(Agents, Baldwin, Saladin, _grid, Terrain, ElapsedTime, dt);
        _hazardSystem.Update(Agents, Terrain, Config, ElapsedTime, dt);

        // 4. Детерминированный ближний бой
        _combatSystem.Update(Agents, _grid, FrameEvents, dt);

        // 5. Обновляем статус исхода (включая прибытие к вратам Рамлы)
        EvaluateOutcome();
    }

    private void EvaluateOutcome()
    {
        // Проверяем прибытие Балдуина IV к вратам Рамлы (Y <= -1350f)
        if (Baldwin.IsAlive && Baldwin.Position.Y <= -1350f &&
            (Outcome is BattleOutcome.SaladinFled_Historical or BattleOutcome.SaladinKilled_TotalRout))
        {
            Outcome = BattleOutcome.CrusadersReachedRamla;
            return;
        }

        // Проверяем прорыв армии Саладина к вратам Рамлы (Y <= -1350f)
        if (Saladin.IsAlive && !Saladin.IsRouting && Saladin.Position.Y <= -1350f)
        {
            Outcome = BattleOutcome.SaladinReachedRamla;
            return;
        }

        if (Outcome != BattleOutcome.InProgress)
            return;

        bool baldwinDead = !Baldwin.IsAlive;
        bool saladinDead = !Saladin.IsAlive;

        if (baldwinDead && saladinDead)
        {
            Outcome = BattleOutcome.BothKilled_MutualAttrition;
            return;
        }
        if (saladinDead)
        {
            Outcome = BattleOutcome.SaladinKilled_TotalRout;
            return;
        }
        if (baldwinDead)
        {
            Outcome = BattleOutcome.BaldwinKilled_CrusaderLoss;
            return;
        }

        int ayyubidsAlive = 0, ayyubidsRouting = 0;
        for (int i = 0; i < Agents.Count; i++)
        {
            var a = Agents[i];
            if (a.IsAlive && a.Faction == Faction.Ayyubids)
            {
                ayyubidsAlive++;
                if (a.IsRouting) ayyubidsRouting++;
            }
        }

        if (Saladin.IsRouting && (Saladin.Position.X > 1550f || (ayyubidsAlive > 0 && ayyubidsRouting >= ayyubidsAlive * 0.90f)))
        {
            Outcome = BattleOutcome.SaladinFled_Historical;
        }
    }
}
