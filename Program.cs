using Raylib_cs;

namespace Montgisard;

internal class Program
{
    static void Main(string[] args)
    {
        if (args.Length >= 2 && args[0] == "--montecarlo" && int.TryParse(args[1], out int runs))
        {
            MonteCarloRunner.Run(new ScenarioConfig(), runs);
            return;
        }
        const int screenWidth = 1440;
        const int screenHeight = 860;

        Raylib.InitWindow(screenWidth, screenHeight, "Битва при Монжизаре (1177) — Агентная тактическая симуляция");
        Raylib.SetTargetFPS(60);

        Font font = LoadCyrillicFont();

        var activeConfig = new ScenarioConfig();
        var draftConfig = CloneConfig(activeConfig);
        var setupScreen = new ScenarioSetupScreen(draftConfig);
        BattleSimulation? sim = null;

        var cameraCtrl = new CameraController(screenWidth, screenHeight);
        var popupManager = new FloatingTextManager();

        bool isSetupScreen = true;
        bool paused = false;
        int simSpeed = 1;
        bool moraleHeatmap = false;
        VisionPerspective perspective = VisionPerspective.Crusaders;

        const float FixedStep = 1f / 60f;
        float accumulator = 0f;

        while (!Raylib.WindowShouldClose())
        {
            float dt = Raylib.GetFrameTime();

            // 1. Окно настройки сценария (на старте или поверх поставленного на паузу боя по [F1])
            if (isSetupScreen || sim == null)
            {
                Raylib.BeginDrawing();

                if (sim != null)
                {
                    Color bgPaused = perspective == VisionPerspective.God
                        ? new Color(235, 224, 200, 255)
                        : new Color(185, 176, 158, 255);
                    Raylib.ClearBackground(bgPaused);

                    Raylib.BeginMode2D(cameraCtrl.Camera);
                    MapRenderer.Draw(sim, perspective);
                    var pausedStats = AgentAndHudRenderer.DrawAgents(sim, moraleHeatmap, perspective);
                    Raylib.EndMode2D();
                    AgentAndHudRenderer.DrawHud(font, sim, pausedStats, true, simSpeed, moraleHeatmap, perspective);
                }
                else
                {
                    Raylib.ClearBackground(new Color(14, 16, 22, 255));
                }

                int action = setupScreen.UpdateAndDraw(font, draftConfig, canClose: sim != null);
                if (action == 1) // Нажата «ОК» — применяем конфиг и стартуем новый бой
                {
                    activeConfig = CloneConfig(draftConfig);
                    sim = new BattleSimulation(activeConfig);
                    popupManager.Clear();
                    accumulator = 0f;
                    paused = false;
                    isSetupScreen = false;
                }
                else if (action == -1 && sim != null) // Нажата «X» или повторно [F1] — закрываем окно и продолжаем бой
                {
                    draftConfig = CloneConfig(activeConfig);
                    setupScreen.SyncBuffersFromConfig(draftConfig);
                    isSetupScreen = false;
                }

                Raylib.EndDrawing();
                continue;
            }

            // 2. Режим симуляции сражения
            cameraCtrl.Update();

            if (Raylib.IsKeyPressed(KeyboardKey.F1))
            {
                draftConfig = CloneConfig(activeConfig);
                setupScreen.SyncBuffersFromConfig(draftConfig);
                isSetupScreen = true;
                continue;
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Space)) paused = !paused;
            if (Raylib.IsKeyPressed(KeyboardKey.M)) moraleHeatmap = !moraleHeatmap;
            if (Raylib.IsKeyPressed(KeyboardKey.One)) simSpeed = 1;
            if (Raylib.IsKeyPressed(KeyboardKey.Two)) simSpeed = 2;
            if (Raylib.IsKeyPressed(KeyboardKey.Three)) simSpeed = 4;

            if (Raylib.IsKeyPressed(KeyboardKey.W))
            {
                activeConfig.Weather = activeConfig.Weather == WeatherType.AutumnRain
                    ? WeatherType.Clear
                    : WeatherType.AutumnRain;
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Tab))
            {
                perspective = perspective switch
                {
                    VisionPerspective.God => VisionPerspective.Crusaders,
                    VisionPerspective.Crusaders => VisionPerspective.Ayyubids,
                    _ => VisionPerspective.God
                };
            }

            // Перезапуск по [R] строго с последним утверждённым конфигом activeConfig
            if (Raylib.IsKeyPressed(KeyboardKey.R))
            {
                activeConfig.RandomSeed++;
                sim = new BattleSimulation(activeConfig);
                popupManager.Clear();
                accumulator = 0f;
            }

            if (!paused)
            {
                accumulator += MathF.Min(dt, 0.1f) * simSpeed;
                while (accumulator >= FixedStep)
                {
                    sim.Step(FixedStep);
                    popupManager.AddFromEvents(sim.FrameEvents);
                    accumulator -= FixedStep;
                }
                popupManager.Update(dt * simSpeed);
            }

            Raylib.BeginDrawing();

            Color bg = perspective == VisionPerspective.God
                ? new Color(235, 224, 200, 255)
                : new Color(185, 176, 158, 255);
            Raylib.ClearBackground(bg);

            Raylib.BeginMode2D(cameraCtrl.Camera);
            MapRenderer.Draw(sim, perspective);
            var stats = AgentAndHudRenderer.DrawAgents(sim, moraleHeatmap, perspective);
            Raylib.EndMode2D();

            popupManager.Draw(cameraCtrl.Camera, font);
            AgentAndHudRenderer.DrawHud(font, sim, stats, paused, simSpeed, moraleHeatmap, perspective);

            Raylib.EndDrawing();
        }

        MapRenderer.Unload();
        Raylib.UnloadFont(font);
        Raylib.CloseWindow();
    }

    private static ScenarioConfig CloneConfig(ScenarioConfig src) => new()
    {
        Name = src.Name,
        RandomSeed = src.RandomSeed,
        Weather = src.Weather,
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

    private static Font LoadCyrillicFont()
    {
        int[] codepoints = new int[351];
        for (int i = 0; i < 95; i++) codepoints[i] = 32 + i;
        for (int i = 0; i < 256; i++) codepoints[95 + i] = 0x0400 + i;
        return Raylib.LoadFontEx(@"C:\Windows\Fonts\arial.ttf", 22, codepoints, codepoints.Length);
    }
}
