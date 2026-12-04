using System.Numerics;

namespace Montgisard;

public class TerrainMap
{
    public enum WaterZone
    {
        DryLand,        // Суша (1.0)
        RiverBankSlope, // Вход и выход с реки — влажный береговой склон
        StoneFord,      // Утоптанный брод на караванной дороге
        DeepRiver       // Глубокое вязкое русло
    }

    public const float BaseVisionRadius = 180f;
    public const float MaxHillVisionBonus = 185f; // С гребня гряды Монжизар обзор до 365f

    // Ось главной гряды холмов Монжизар (с северо-запада на юго-восток)
    public Vector2 RidgeStart { get; } = new(-640f, -420f);
    public Vector2 RidgeEnd { get; } = new(-490f, 120f);
    public float RidgeBaseRadius { get; } = 360f;

    // Горизонтальное русло реки / вади (Нахаль Сорек) и береговые спуски
    public float RiverStartX { get; } = -1500f;
    public float RiverYMin { get; } = 235f;
    public float RiverYMax { get; } = 365f;
    public float BankSlopeWidth { get; } = 35f;

    // Узкий каменистый брод на месте древней дороги Газа — Рамла
    public float FordXMin { get; } = 130f;
    public float FordXMax { get; } = 290f;

    private readonly ScenarioConfig _config;

    public TerrainMap(ScenarioConfig config)
    {
        _config = config;
    }

    public float GetElevation(Vector2 pos)
    {
        Vector2 closestOnRidge = ClosestPointOnSegment(RidgeStart, RidgeEnd, pos);
        float dist = Vector2.Distance(pos, closestOnRidge);

        float angle = MathF.Atan2(pos.Y - closestOnRidge.Y, pos.X - closestOnRidge.X);
        float spurNoise =
            MathF.Sin(angle * 3f + 0.7f) * 48f +
            MathF.Cos(angle * 5f - 1.2f) * 28f +
            MathF.Sin(pos.X * 0.012f) * MathF.Cos(pos.Y * 0.012f) * 35f;

        float effectiveRadius = RidgeBaseRadius + spurNoise;
        float mainRidgeHeight = 0f;
        if (dist < effectiveRadius)
        {
            float t = 1f - (dist / effectiveRadius);
            float peakMod = 0.88f + 0.12f * MathF.Sin(pos.Y * 0.011f + 0.5f);
            mainRidgeHeight = (t * t * (3f - 2f * t)) * peakMod;
        }

        float easternHills = 0f;
        if (pos.X > 720f && pos.Y < 160f)
        {
            float eastT = Math.Clamp((pos.X - 720f) / 650f, 0f, 1f);
            float wave = 0.5f + 0.5f * MathF.Sin(pos.Y * 0.008f + pos.X * 0.004f);
            easternHills = eastT * wave * 0.42f;
        }

        if (IsInRiverCrossing(pos))
            return 0f;

        return Math.Clamp(MathF.Max(mainRidgeHeight, easternHills), 0f, 1f);
    }

    public float GetVisionRadius(Vector2 pos)
    {
        float weatherMult = _config.Weather == WeatherType.AutumnRain ? 0.72f : 1.0f; // Ливень режет обзор на 28%
        return (BaseVisionRadius + GetElevation(pos) * MaxHillVisionBonus) * weatherMult;
    }

    public WaterZone GetWaterZone(Vector2 pos)
    {
        if (pos.X < RiverStartX) return WaterZone.DryLand;

        float curveOffset = MathF.Sin(pos.X * 0.004f) * 32f + MathF.Cos(pos.X * 0.011f) * 10f;
        float topWater = RiverYMin + curveOffset;
        float bottomWater = RiverYMax + curveOffset;

        if (pos.Y >= topWater && pos.Y <= bottomWater)
        {
            if (pos.X >= FordXMin && pos.X <= FordXMax)
                return WaterZone.StoneFord;

            return WaterZone.DeepRiver;
        }

        if (pos.Y >= (topWater - BankSlopeWidth) && pos.Y <= (bottomWater + BankSlopeWidth))
        {
            return WaterZone.RiverBankSlope;
        }

        return WaterZone.DryLand;
    }

    public bool IsInRiverCrossing(Vector2 pos) => GetWaterZone(pos) != WaterZone.DryLand;

    public float GetSpeedMultiplier(Vector2 pos, Vector2 moveDirection)
    {
        bool isRain = _config.Weather == WeatherType.AutumnRain;
        float mudMult = isRain ? 0.90f : 1.0f; // Размокший грунт на равнине

        // Масштаб скорости переправы относительно базового значения RiverCrossingPenalty = 0.45f
        float crossingScale = _config.RiverCrossingPenalty / 0.45f;

        switch (GetWaterZone(pos))
        {
            case WaterZone.DeepRiver:
                return Math.Clamp((isRain ? 0.34f : 0.45f) * crossingScale, 0.08f, 1.0f);
            case WaterZone.StoneFord:
                return Math.Clamp((isRain ? 0.58f : 0.72f) * crossingScale, 0.12f, 1.0f);
            case WaterZone.RiverBankSlope:
                return Math.Clamp((isRain ? 0.70f : 0.85f) * crossingScale, 0.15f, 1.0f);
        }

        float elevation = GetElevation(pos);
        if (elevation > 0.01f && moveDirection.LengthSquared() > 0.01f)
        {
            const float eps = 8f;
            float hX = GetElevation(pos + new Vector2(eps, 0)) - GetElevation(pos - new Vector2(eps, 0));
            float hY = GetElevation(pos + new Vector2(0, eps)) - GetElevation(pos - new Vector2(0, eps));
            Vector2 downhill = new(-hX, -hY);

            if (downhill.LengthSquared() > 0.00001f)
            {
                float alignment = Vector2.Dot(Vector2.Normalize(moveDirection), Vector2.Normalize(downhill));
                if (alignment > 0f)
                    return (1f + alignment * 0.75f * elevation) * mudMult;
            }
        }

        return mudMult;
    }

    private static Vector2 ClosestPointOnSegment(Vector2 a, Vector2 b, Vector2 p)
    {
        Vector2 ab = b - a;
        float lenSq = ab.LengthSquared();
        if (lenSq < 0.0001f) return a;
        float t = Math.Clamp(Vector2.Dot(p - a, ab) / lenSq, 0f, 1f);
        return a + ab * t;
    }
}
