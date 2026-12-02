using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Montgisard;

public static class MonteCarloRunner
{
    private record RunRecord(
        int RunId,
        int Seed,
        WeatherType Weather,
        BattleOutcome Outcome,
        double DurationMinutes,
        int CrusadersAlive,
        int CrusadersCombatDead,
        int CrusadersEnvDead,
        int AyyubidsAlive,
        int AyyubidsCombatDead,
        int AyyubidsCrushDead,
        int AyyubidsDrowned,
        int AyyubidsColdDead,
        bool BaldwinSurvived,
        bool SaladinSurvived);

    public static void Run(ScenarioConfig baseTemplate, int iterationsPerWeather = 10)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var invCulture = CultureInfo.InvariantCulture;

        WeatherType[] weathers = { WeatherType.AutumnRain, WeatherType.Clear };
        int totalRuns = iterationsPerWeather * weathers.Length;

        Console.WriteLine("=================================================================================");
        Console.WriteLine($"ПАКЕТНАЯ СИМУЛЯЦИЯ МОНТЕ-КАРЛО: {baseTemplate.Name}");
        Console.WriteLine($"Прогонов на каждую погоду: {iterationsPerWeather} | Всего битв: {totalRuns} | Базовый Seed: {baseTemplate.RandomSeed}");
        Console.WriteLine("=================================================================================");

        var allRecords = new List<RunRecord>(totalRuns);
        var sw = Stopwatch.StartNew();

        const float fixedStep = 1f / 60f;
        const float maxSimTime = 36.0f;
        int globalRunId = 0;

        foreach (var weather in weathers)
        {
            Console.WriteLine($"\n>>> Запуск серии: Погода = {weather} ({iterationsPerWeather} симуляций)...");

            for (int r = 0; r < iterationsPerWeather; r++)
            {
                globalRunId++;
                int seed = baseTemplate.RandomSeed + r;
                var cfg = CloneWithSeedAndWeather(baseTemplate, seed, weather);

                var sim = new BattleSimulation(cfg);
                float postOutcomeTime = 0f;

                while (sim.ElapsedTime < maxSimTime)
                {
                    sim.Step(fixedStep);

                    if (sim.Outcome != BattleOutcome.InProgress)
                    {
                        postOutcomeTime += fixedStep;
                        if (postOutcomeTime >= 3.0f)
                            break;
                    }
                }

                int crAlive = 0, crCombat = 0, crEnv = 0;
                int ayAlive = 0, ayCombat = 0, ayCrush = 0, ayDrown = 0, ayCold = 0;

                for (int i = 0; i < sim.Agents.Count; i++)
                {
                    var a = sim.Agents[i];
                    if (a.IsAlive)
                    {
                        if (a.Faction == Faction.Crusaders) crAlive++;
                        else ayAlive++;
                    }
                    else if (a.Faction == Faction.Crusaders)
                    {
                        if (a.CauseOfDeath == DeathCause.Combat) crCombat++;
                        else crEnv++;
                    }
                    else
                    {
                        switch (a.CauseOfDeath)
                        {
                            case DeathCause.Combat: ayCombat++; break;
                            case DeathCause.CrowdCrush: ayCrush++; break;
                            case DeathCause.Drowning: ayDrown++; break;
                            case DeathCause.Hypothermia: ayCold++; break;
                        }
                    }
                }

                allRecords.Add(new RunRecord(
                    RunId: globalRunId,
                    Seed: seed,
                    Weather: weather,
                    Outcome: sim.Outcome,
                    DurationMinutes: sim.ElapsedTime * 7.5,
                    CrusadersAlive: crAlive,
                    CrusadersCombatDead: crCombat,
                    CrusadersEnvDead: crEnv,
                    AyyubidsAlive: ayAlive,
                    AyyubidsCombatDead: ayCombat,
                    AyyubidsCrushDead: ayCrush,
                    AyyubidsDrowned: ayDrown,
                    AyyubidsColdDead: ayCold,
                    BaldwinSurvived: sim.Baldwin.IsAlive,
                    SaladinSurvived: sim.Saladin.IsAlive));

                double pct = (r + 1) * 100.0 / iterationsPerWeather;
                double speed = globalRunId / Math.Max(0.01, sw.Elapsed.TotalSeconds);
                Console.WriteLine($"  [{weather}] Прогресс: {r + 1}/{iterationsPerWeather} ({pct:F0}%) | Прошло: {sw.Elapsed.TotalSeconds:F1} сек ({speed:F2} битв/сек)");
            }
        }

        sw.Stop();

        // Создаём папку MonteCarlo_Results/<Дата_Время>_N<Количество> прямо рядом с .sln
        string solutionDir = ResolveSolutionDirectory();
        string timestampFolder = $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_N{totalRuns}";
        string outputDir = Path.Combine(solutionDir, "MonteCarlo_Results", timestampFolder);
        Directory.CreateDirectory(outputDir);

        string runsPath = Path.Combine(outputDir, "montecarlo_runs.csv");
        string summaryPath = Path.Combine(outputDir, "montecarlo_summary.csv");

        // 1. Запись детального лога всех прогонов
        var runsCsv = new StringBuilder(allRecords.Count * 120);
        runsCsv.AppendLine("RunId;Seed;Weather;Outcome;DurationMinutes;CrusadersAlive;CrusadersCombatDead;CrusadersEnvDead;AyyubidsAlive;AyyubidsCombatDead;AyyubidsCrushDead;AyyubidsDrowned;AyyubidsColdDead;BaldwinSurvived;SaladinSurvived");

        foreach (var rec in allRecords)
        {
            runsCsv.AppendLine(string.Format(invCulture,
                "{0};{1};{2};{3};{4:F1};{5};{6};{7};{8};{9};{10};{11};{12};{13};{14}",
                rec.RunId, rec.Seed, rec.Weather, rec.Outcome, rec.DurationMinutes,
                rec.CrusadersAlive, rec.CrusadersCombatDead, rec.CrusadersEnvDead,
                rec.AyyubidsAlive, rec.AyyubidsCombatDead, rec.AyyubidsCrushDead, rec.AyyubidsDrowned, rec.AyyubidsColdDead,
                rec.BaldwinSurvived ? 1 : 0, rec.SaladinSurvived ? 1 : 0));
        }
        File.WriteAllText(runsPath, runsCsv.ToString(), Encoding.UTF8);

        // 2. Агрегация статистики (Mean, StdDev, Median, 95% CI) и запись сводки
        var summaryCsv = new StringBuilder();
        summaryCsv.AppendLine("Weather;Iterations;Outcome;Count;ProbabilityPct;CI95_LowPct;CI95_HighPct;CrusaderDead_Mean;CrusaderDead_StdDev;CrusaderDead_Median;AyyubidTotalDead_Mean;AyyubidTotalDead_StdDev;AyyubidTotalDead_Median;AyyubidCombat_Mean;AyyubidCrush_Mean;AyyubidDrowned_Mean;AyyubidCold_Mean");

        Console.WriteLine("\n=================================================================================");
        Console.WriteLine("ИТОГОВАЯ СТАТИСТИЧЕСКАЯ СВОДКА (СРАВНЕНИЕ ПОГОДНЫХ УСЛОВИЙ)");
        Console.WriteLine("=================================================================================");

        foreach (var weather in weathers)
        {
            var group = allRecords.Where(x => x.Weather == weather).ToList();
            int n = group.Count;

            var crDead = group.Select(x => (double)(x.CrusadersCombatDead + x.CrusadersEnvDead)).ToArray();
            var ayTotalDead = group.Select(x => (double)(x.AyyubidsCombatDead + x.AyyubidsCrushDead + x.AyyubidsDrowned + x.AyyubidsColdDead)).ToArray();

            var (crMean, crStd, crMed) = CalcStats(crDead);
            var (ayMean, ayStd, ayMed) = CalcStats(ayTotalDead);

            double avgCombat = group.Average(x => x.AyyubidsCombatDead);
            double avgCrush = group.Average(x => x.AyyubidsCrushDead);
            double avgDrown = group.Average(x => x.AyyubidsDrowned);
            double avgCold = group.Average(x => x.AyyubidsColdDead);

            Console.WriteLine($"\nПогода: {weather} (N = {n}):");
            Console.WriteLine($"  Потери крестоносцев: Среднее = {crMean:F1} ± {crStd:F1} | Медиана = {crMed:F0}");
            Console.WriteLine($"  Потери Айюбидов    : Среднее = {ayMean:F0} ± {ayStd:F0} | Медиана = {ayMed:F0} (бой: {avgCombat:F0}, давка: {avgCrush:F0}, вода: {avgDrown:F0}, холод: {avgCold:F0})");

            foreach (BattleOutcome outcome in Enum.GetValues<BattleOutcome>())
            {
                int count = group.Count(x => x.Outcome == outcome);
                if (outcome == BattleOutcome.InProgress && count == 0) continue;

                double p = (double)count / n;
                double se = Math.Sqrt(p * (1.0 - p) / n);
                double ciLow = Math.Max(0.0, (p - 1.96 * se) * 100.0);
                double ciHigh = Math.Min(100.0, (p + 1.96 * se) * 100.0);

                Console.WriteLine($"    {outcome,-28}: {count,4}/{n} ({p * 100.0:F1}% | 95% CI: [{ciLow:F1}%; {ciHigh:F1}%])");

                summaryCsv.AppendLine(string.Format(invCulture,
                    "{0};{1};{2};{3};{4:F2};{5:F2};{6:F2};{7:F1};{8:F1};{9:F0};{10:F0};{11:F0};{12:F0};{13:F0};{14:F0};{15:F0};{16:F0}",
                    weather, n, outcome, count, p * 100.0, ciLow, ciHigh,
                    crMean, crStd, crMed, ayMean, ayStd, ayMed,
                    avgCombat, avgCrush, avgDrown, avgCold));
            }
        }

        File.WriteAllText(summaryPath, summaryCsv.ToString(), Encoding.UTF8);

        Console.WriteLine($"\nОбщее время расчёта: {sw.Elapsed.TotalSeconds:F2} сек ({totalRuns / Math.Max(0.01, sw.Elapsed.TotalSeconds):F2} битв/сек)");
        Console.WriteLine($"Результаты сохранены в папку: {outputDir}");
    }

    private static string ResolveSolutionDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (dir.GetFiles("*.sln").Length > 0 || dir.GetFiles("*.csproj").Length > 0)
                return dir.FullName;
            dir = dir.Parent;
        }
        return Directory.GetCurrentDirectory();
    }
    private static (double Mean, double StdDev, double Median) CalcStats(double[] values)
    {
        if (values.Length == 0) return (0, 0, 0);
        double mean = values.Average();
        double variance = values.Sum(v => (v - mean) * (v - mean)) / values.Length;
        double stdDev = Math.Sqrt(variance);
        Array.Sort(values);
        double median = values.Length % 2 == 0
        ? (values[values.Length / 2 - 1] + values[values.Length / 2]) * 0.5
        : values[values.Length / 2];
        return (mean, stdDev, median);
    }
    private static ScenarioConfig CloneWithSeedAndWeather(ScenarioConfig src, int seed, WeatherType weather) => new()
    {
        Name = src.Name,
        RandomSeed = seed,
        Weather = weather,
        BlessedDeathCount = src.BlessedDeathCount,
        TemplarCount = src.TemplarCount,
        HospitallerCount = src.HospitallerCount,
        SecularKnightsCount = src.SecularKnightsCount,
        TurcopolesCount = src.TurcopolesCount,
        CrusaderInfantryCount = src.CrusaderInfantryCount,
        SaladinBodyguardCount = src.SaladinBodyguardCount,
        MamlukCavCount = src.MamlukCavCount,
        AyyubidSkirmishersCount = src.AyyubidSkirmishersCount,
        AyyubidInfantryCount = src.AyyubidInfantryCount,
        BaggageTrainCount = src.BaggageTrainCount,
        ColumnStretchLength = src.ColumnStretchLength,
        CommandDelaySeconds = src.CommandDelaySeconds,
        RiverCrossingPenalty = src.RiverCrossingPenalty
    };
}