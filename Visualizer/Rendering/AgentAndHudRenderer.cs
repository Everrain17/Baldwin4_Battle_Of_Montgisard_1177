using System.Numerics;
using Raylib_cs;

namespace Montgisard;

public static class AgentAndHudRenderer
{
    public struct BattleStatsSnapshot
    {
        public int CrusadersAlive;
        public int CrusadersCombatDead;
        public int CrusadersCrushDead;
        public int CrusadersDrowned;
        public int CrusadersHypothermia;

        public int AyyubidsAlive;
        public int AyyubidsCombatDead;
        public int AyyubidsCrushDead;
        public int AyyubidsDrowned;
        public int AyyubidsHypothermia;
        public int AyyubidsRouting;
    }

    public static BattleStatsSnapshot DrawAgents(
        BattleSimulation sim, bool moraleHeatmap, VisionPerspective perspective)
    {
        var stats = new BattleStatsSnapshot();
        var agents = sim.Agents;

        if (perspective != VisionPerspective.God)
        {
            Faction viewerFaction = perspective == VisionPerspective.Crusaders ? Faction.Crusaders : Faction.Ayyubids;
            Color visionTint = viewerFaction == Faction.Crusaders
                ? new Color((byte)255, (byte)248, (byte)225, (byte)8)
                : new Color((byte)220, (byte)250, (byte)230, (byte)8);

            for (int i = 0; i < agents.Count; i += 45)
            {
                var a = agents[i];
                if (!a.IsAlive || a.Faction != viewerFaction) continue;
                float r = sim.Terrain.GetVisionRadius(a.Position);
                Raylib.DrawCircleV(a.Position, r, visionTint);
            }
        }

        for (int i = 0; i < agents.Count; i++)
        {
            var a = agents[i];

            if (!a.IsAlive)
            {
                if (a.Faction == Faction.Crusaders)
                {
                    switch (a.CauseOfDeath)
                    {
                        case DeathCause.CrowdCrush: stats.CrusadersCrushDead++; break;
                        case DeathCause.Drowning: stats.CrusadersDrowned++; break;
                        case DeathCause.Hypothermia: stats.CrusadersHypothermia++; break;
                        default: stats.CrusadersCombatDead++; break;
                    }
                }
                else
                {
                    switch (a.CauseOfDeath)
                    {
                        case DeathCause.CrowdCrush: stats.AyyubidsCrushDead++; break;
                        case DeathCause.Drowning: stats.AyyubidsDrowned++; break;
                        case DeathCause.Hypothermia: stats.AyyubidsHypothermia++; break;
                        default: stats.AyyubidsCombatDead++; break;
                    }
                }
                continue;
            }

            if (a.Faction == Faction.Crusaders) stats.CrusadersAlive++;
            else
            {
                stats.AyyubidsAlive++;
                if (a.IsRouting) stats.AyyubidsRouting++;
            }

            bool isSpotted = perspective switch
            {
                VisionPerspective.Crusaders => a.Faction == Faction.Crusaders || a.IsVisibleToCrusaders,
                VisionPerspective.Ayyubids => a.Faction == Faction.Ayyubids || a.IsVisibleToAyyubids,
                _ => true
            };

            Color c;
            if (!isSpotted)
            {
                c = new Color((byte)65, (byte)62, (byte)58, (byte)115);
            }
            else if (moraleHeatmap)
            {
                byte g = (byte)(255 * Math.Clamp(a.CurrentMorale / 100f, 0f, 1f));
                byte r = (byte)(255 - g);
                c = new Color(r, g, (byte)35, (byte)255);
            }
            else
            {
                c = a.Type switch
                {
                    UnitType.BaldwinIV => new Color((byte)255, (byte)215, (byte)0, (byte)255),
                    UnitType.BlessedDeathGuard => new Color((byte)255, (byte)255, (byte)255, (byte)255),
                    UnitType.TemplarKnight => new Color((byte)255, (byte)20, (byte)20, (byte)255),
                    UnitType.HospitallerKnight => new Color((byte)220, (byte)15, (byte)35, (byte)255),
                    UnitType.SecularKnight => new Color((byte)255, (byte)65, (byte)30, (byte)255),
                    UnitType.Turcopole => new Color((byte)255, (byte)140, (byte)20, (byte)255),
                    UnitType.CrusaderInfantry => new Color((byte)200, (byte)45, (byte)45, (byte)255),
                    UnitType.Saladin => new Color((byte)0, (byte)230, (byte)110, (byte)255),
                    UnitType.SaladinBodyguard => new Color((byte)10, (byte)165, (byte)75, (byte)255),
                    UnitType.MamlukHeavyCav => new Color((byte)30, (byte)190, (byte)95, (byte)255),
                    UnitType.BaggageTrain => new Color((byte)145, (byte)115, (byte)75, (byte)230),
                    _ => a.IsRouting
                        ? new Color((byte)210, (byte)200, (byte)80, (byte)220)
                        : (a.IsAlerted ? new Color((byte)40, (byte)205, (byte)105, (byte)255) : new Color((byte)65, (byte)145, (byte)95, (byte)230))
                };
            }

            float radius = a.IsLeader ? 6.5f :
                (a.Type is UnitType.TemplarKnight or UnitType.HospitallerKnight or UnitType.SecularKnight
                    or UnitType.BlessedDeathGuard or UnitType.SaladinBodyguard or UnitType.MamlukHeavyCav ? 3.0f : 2.1f);

            Raylib.DrawCircleV(a.Position, radius, c);
            if (a.IsLeader && isSpotted)
                Raylib.DrawCircleLinesV(a.Position, radius + 2f, Color.Black);
        }

        return stats;
    }

    public static void DrawHud(Font font, BattleSimulation sim, BattleStatsSnapshot stats,
        bool paused, int speed, bool moraleHeatmap, VisionPerspective perspective)
    {
        string viewName = perspective switch
        {
            VisionPerspective.Crusaders => "Крестоносцы (Балдуин IV)",
            VisionPerspective.Ayyubids => "Айюбиды (Саладин)",
            _ => "Полный обзор (Без тумана)"
        };

        string weatherName = sim.Config.Weather == WeatherType.AutumnRain
            ? "Осенний ливень и холод"
            : "Ясно (сухой грунт)";

        double totalHistoricalMinutes = sim.ElapsedTime * 7.5;
        int currentTotalMinutes = 14 * 60 + (int)totalHistoricalMinutes;
        int hours = (currentTotalMinutes / 60) % 24;
        int minutes = currentTotalMinutes % 60;
        int elapsedHours = (int)totalHistoricalMinutes / 60;
        int elapsedMins = (int)totalHistoricalMinutes % 60;

        int screenW = Raylib.GetScreenWidth();
        int screenH = Raylib.GetScreenHeight();

        // 1. ЛЕВЫЙ НИЖНИЙ БЛОК: Основная штабная сводка и управление
        const int hudWidth = 560;
        const int hudHeight = 335;
        int hudX = 12;
        int hudY = screenH - hudHeight - 12;

        Raylib.DrawRectangle(hudX, hudY, hudWidth, hudHeight, new Color((byte)18, (byte)20, (byte)26, (byte)222));
        Raylib.DrawRectangleLines(hudX, hudY, hudWidth, hudHeight, new Color((byte)70, (byte)75, (byte)90, (byte)180));

        int textX = hudX + 12;
        Raylib.DrawTextEx(font,
            $"25.11.1177 | Время: {hours:D2}:{minutes:D2} (идёт {elapsedHours}ч {elapsedMins:D2}м) | Seed: {sim.Config.RandomSeed}",
            new Vector2(textX, hudY + 10), 17, 1, Color.White);

        Raylib.DrawTextEx(font, $"Крестоносцы в строю: {stats.CrusadersAlive}",
            new Vector2(textX, hudY + 38), 18, 1, new Color((byte)255, (byte)115, (byte)115, (byte)255));
        Raylib.DrawTextEx(font, $"Айюбиды (в строю / бегут): {stats.AyyubidsAlive} / {stats.AyyubidsRouting}",
            new Vector2(textX, hudY + 62), 18, 1, new Color((byte)115, (byte)235, (byte)155, (byte)255));

        int crusaderEnvDead = stats.CrusadersCrushDead + stats.CrusadersDrowned + stats.CrusadersHypothermia;
        int ayyubidEnvDead = stats.AyyubidsCrushDead + stats.AyyubidsDrowned + stats.AyyubidsHypothermia;

        Raylib.DrawTextEx(font, "Пали (Всего = В бою + От стихии и паники):",
            new Vector2(textX, hudY + 92), 18, 1, new Color((byte)230, (byte)90, (byte)90, (byte)255));
        Raylib.DrawTextEx(font, $"  Крестоносцы: {stats.CrusadersCombatDead + crusaderEnvDead} ({stats.CrusadersCombatDead} в бою / {crusaderEnvDead} стихия)",
            new Vector2(textX, hudY + 116), 17, 1, new Color((byte)255, (byte)150, (byte)150, (byte)255));
        Raylib.DrawTextEx(font, $"  Айюбиды: {stats.AyyubidsCombatDead + ayyubidEnvDead} ({stats.AyyubidsCombatDead} в бою / {ayyubidEnvDead} стихия)",
            new Vector2(textX, hudY + 140), 17, 1, new Color((byte)160, (byte)230, (byte)180, (byte)255));

        Raylib.DrawTextEx(font, $"Статус: {FormatOutcome(sim.Outcome)}",
            new Vector2(textX, hudY + 170), 19, 1, Color.Gold);
        Raylib.DrawTextEx(font, $"Обзор [Tab]: {viewName}",
            new Vector2(textX, hudY + 200), 17, 1, Color.SkyBlue);
        Raylib.DrawTextEx(font, $"Погода [W]: {weatherName}",
            new Vector2(textX, hudY + 226), 17, 1, new Color((byte)150, (byte)205, (byte)255, (byte)255));
        Raylib.DrawTextEx(font, $"Режим [M]: {(moraleHeatmap ? "Тепловая карта морали" : "Рода войск и фракции")}",
            new Vector2(textX, hudY + 252), 16, 1, Color.LightGray);
        Raylib.DrawTextEx(font, $"[Space] {(paused ? "ПУСК" : "Пауза")} | [1/2/3] Скорость x{speed} | [R] Новый прогон",
            new Vector2(textX, hudY + 278), 16, 1, Color.LightGray);
        Raylib.DrawTextEx(font, $"[ПКМ/СКМ] Двигать карту | [Колесо] Приблизить",
            new Vector2(textX, hudY + 302), 16, 1, Color.Gray);

        // 2. ПРАВЫЙ НИЖНИЙ БЛОК: Детализация небоевых потерь (Давка / Вода / Холод)
        const int envW = 390;
        const int envH = 185;
        int envX = screenW - envW - 12;
        int envY = screenH - envH - 12;

        Raylib.DrawRectangle(envX, envY, envW, envH, new Color((byte)18, (byte)22, (byte)30, (byte)222));
        Raylib.DrawRectangleLines(envX, envY, envW, envH, new Color((byte)85, (byte)120, (byte)160, (byte)190));
        int ex = envX + 12;
        Raylib.DrawTextEx(font, "Потери от паники и стихии:", new Vector2(ex, envY + 10), 18, 1, new Color((byte)145, (byte)200, (byte)255, (byte)255));
        Raylib.DrawTextEx(font, "Армия Саладина (Айюбиды):", new Vector2(ex, envY + 38), 17, 1, new Color((byte)115, (byte)235, (byte)155, (byte)255));
        Raylib.DrawTextEx(font, $"  - Давка в толпе: {stats.AyyubidsCrushDead}", new Vector2(ex, envY + 60), 16, 1, Color.LightGray);
        Raylib.DrawTextEx(font, $"  - Утонули в русле: {stats.AyyubidsDrowned}", new Vector2(ex, envY + 80), 16, 1, Color.LightGray);
        Raylib.DrawTextEx(font, $"  - Переохлаждение (ливень): {stats.AyyubidsHypothermia}", new Vector2(ex, envY + 100), 16, 1, Color.LightGray);
        Raylib.DrawTextEx(font, "Армия Балдуина IV (Крестоносцы):", new Vector2(ex, envY + 126), 17, 1, new Color((byte)255, (byte)115, (byte)115, (byte)255));
        Raylib.DrawTextEx(font, $"  - Давка / Вода / Холод: {stats.CrusadersCrushDead} / {stats.CrusadersDrowned} / {stats.CrusadersHypothermia}",
        new Vector2(ex, envY + 148), 16, 1, Color.LightGray);
        // 3. ВЕРХНИЙ БАННЕР ИСХОДА БИТВЫ
        if (sim.Outcome != BattleOutcome.InProgress)
        {
            string bannerText = sim.Outcome switch
            {
                BattleOutcome.CrusadersReachedRamla => "ПОБЕДА! ВОЙСКА БАЛДУИНА IV ДОБРАЛИСЬ ДО РАМЛЫ!",
                BattleOutcome.SaladinReachedRamla => "ПОРАЖЕНИЕ: ВОЙСКА САЛАДИНА ДОБРАЛИСЬ ДО РАМЛЫ!",
                BattleOutcome.SaladinFled_Historical => "ПОБЕДА БАЛДУИНА IV! САЛАДИН БЕЖИТ С ПОЛЯ БОЯ!",
                BattleOutcome.SaladinKilled_TotalRout => "ПОБЕДА БАЛДУИНА IV! СУЛТАН САЛАДИН ПОГИБ!",
                BattleOutcome.BaldwinKilled_CrusaderLoss => "ПОРАЖЕНИЕ: КОРОЛЬ БАЛДУИН IV ПАЛ В БОЮ!",
                BattleOutcome.BothKilled_MutualAttrition => "КРОВАВАЯ НИЧЬЯ: ОБА ЛИДЕРА ПОГИБЛИ!",
                _ => ""
            };
            Color bannerColor = sim.Outcome is BattleOutcome.CrusadersReachedRamla
            or BattleOutcome.SaladinFled_Historical
            or BattleOutcome.SaladinKilled_TotalRout
            ? new Color((byte)255, (byte)55, (byte)55, (byte)255)
            : Color.Orange;
            Vector2 textSize = Raylib.MeasureTextEx(font, bannerText, 26, 1);
            float boxW = textSize.X + 40f;
            float boxX = (screenW - boxW) / 2f;
            Raylib.DrawRectangle((int)boxX, 16, (int)boxW, 46, new Color((byte)15, (byte)15, (byte)20, (byte)230));
            Raylib.DrawRectangleLines((int)boxX, 16, (int)boxW, 46, bannerColor);
            Raylib.DrawTextEx(font, bannerText, new Vector2(boxX + 20f, 26f), 26, 1, bannerColor);
        }
    }
    private static string FormatOutcome(BattleOutcome outcome) => outcome switch
    {
        BattleOutcome.InProgress => "Идёт сражение...",
        BattleOutcome.CrusadersReachedRamla => "Победа! Войска Балдуина IV добрались до Рамлы!",
        BattleOutcome.SaladinReachedRamla => "Поражение: войска Саладина добрались до Рамлы!",
        BattleOutcome.SaladinFled_Historical => "Победа Балдуина IV! Саладин бежит!",
        BattleOutcome.SaladinKilled_TotalRout => "Победа! Султан Саладин погиб!",
        BattleOutcome.BaldwinKilled_CrusaderLoss => "Король Балдуин IV пал в бою!",
        BattleOutcome.BothKilled_MutualAttrition => "Оба лидера погибли в схватке!",
        _ => outcome.ToString()
    };
}