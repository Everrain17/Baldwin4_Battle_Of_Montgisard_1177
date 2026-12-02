using System.Numerics;
using Raylib_cs;

namespace Montgisard;

public static class MapRenderer
{
    private static Texture2D? _bakedMapTexture;

    private const float MapMinX = -1200f;
    private const float MapMaxX = 5200f;
    private const float MapMinY = -1780f; // Обрез карты сразу за северной стеной Рамлы
    private const float MapMaxY = 1200f;

    public const float RamlaCenterX = 210f;
    public const float RamlaGateY = -1400f;

    private static Texture2D GetOrCreateTopographicMap(TerrainMap terrain)
    {
        if (_bakedMapTexture.HasValue)
            return _bakedMapTexture.Value;

        const int texW = 1920;
        const int texH = 900;

        Image img = Raylib.GenImageColor(texW, texH, new Color((byte)216, (byte)202, (byte)172, (byte)255));
        var rng = new Random(1177);

        float worldW = MapMaxX - MapMinX;
        float worldH = MapMaxY - MapMinY;

        for (int py = 0; py < texH; py++)
        {
            float wy = MapMinY + (py / (float)texH) * worldH;

            for (int px = 0; px < texW; px++)
            {
                float wx = MapMinX + (px / (float)texW) * worldW;
                Vector2 worldPos = new(wx, wy);

                int grain = rng.Next(-11, 12);

                float elev = terrain.GetElevation(worldPos);
                float elevSun = terrain.GetElevation(worldPos + new Vector2(-14f, 10f));
                float slopeShade = (elev - elevSun) * 140f;

                float r = 216f - elev * 46f + slopeShade + grain;
                float g = 202f - elev * 52f + slopeShade * 0.9f + grain;
                float b = 170f - elev * 58f + slopeShade * 0.75f + grain;

                if (elev > 0.03f)
                {
                    float contourPhase = (elev / 0.14f) % 1f;
                    if (contourPhase < 0.07f)
                    {
                        r -= 28f;
                        g -= 30f;
                        b -= 32f;
                    }
                }

                // Древняя караванная дорога (Газа — Рамла), упирающаяся в Южные ворота Рамлы
                if (wy >= RamlaGateY)
                {
                    float roadCenterX = (terrain.FordXMin + terrain.FordXMax) * 0.5f + MathF.Sin(wy * 0.0025f) * 35f;
                    float distToRoad = MathF.Abs(wx - roadCenterX);
                    if (distToRoad < 24f)
                    {
                        float roadFactor = 1f - (distToRoad / 24f);
                        r = r * (1f - roadFactor * 0.35f) + 182f * (roadFactor * 0.35f);
                        g = g * (1f - roadFactor * 0.35f) + 165f * (roadFactor * 0.35f);
                        b = b * (1f - roadFactor * 0.35f) + 132f * (roadFactor * 0.35f);
                    }
                }

                var waterZone = terrain.GetWaterZone(worldPos);
                if (waterZone == TerrainMap.WaterZone.RiverBankSlope)
                {
                    r = r * 0.55f + 145f * 0.45f;
                    g = g * 0.55f + 148f * 0.45f;
                    b = b * 0.55f + 128f * 0.45f;
                }
                else if (waterZone == TerrainMap.WaterZone.StoneFord)
                {
                    r = 165f + grain * 0.8f;
                    g = 192f + grain * 0.8f;
                    b = 192f + grain * 0.8f;
                }
                else if (waterZone == TerrainMap.WaterZone.DeepRiver)
                {
                    r = 105f + grain * 0.6f;
                    g = 158f + grain * 0.6f;
                    b = 194f + grain * 0.6f;
                }

                Color pixelColor = new(
                    (byte)Math.Clamp(r, 0, 255),
                    (byte)Math.Clamp(g, 0, 255),
                    (byte)Math.Clamp(b, 0, 255),
                    (byte)255);

                Raylib.ImageDrawPixel(ref img, px, py, pixelColor);
            }
        }

        for (int i = 0; i < 3200; i++)
        {
            int bx = rng.Next(texW);
            int by = rng.Next(texH);
            Raylib.ImageDrawCircle(ref img, bx, by, rng.Next(1, 3), new Color((byte)145, (byte)152, (byte)112, (byte)170));
        }

        Texture2D tex = Raylib.LoadTextureFromImage(img);
        Raylib.SetTextureFilter(tex, TextureFilter.Bilinear);
        Raylib.UnloadImage(img);
        _bakedMapTexture = tex;
        return tex;
    }

    public static void Draw(BattleSimulation sim, VisionPerspective perspective)
    {
        Texture2D mapTex = GetOrCreateTopographicMap(sim.Terrain);

        bool isRain = sim.Config.Weather == WeatherType.AutumnRain;
        Color tint = perspective != VisionPerspective.God
            ? new Color((byte)185, (byte)185, (byte)180, (byte)255)
            : (isRain ? new Color((byte)215, (byte)220, (byte)225, (byte)255) : Color.White);

        Rectangle src = new(0, 0, mapTex.Width, mapTex.Height);
        Rectangle dst = new(MapMinX, MapMinY, MapMaxX - MapMinX, MapMaxY - MapMinY);
        Raylib.DrawTexturePro(mapTex, src, dst, Vector2.Zero, 0f, tint);

        // Укреплённый город-крепость Рамла на северном обрезе карты
        DrawRamlaCity();

        // Аура моральной стойкости вокруг Балдуина IV
        if (sim.Baldwin.IsAlive && !sim.Baldwin.IsRouting)
        {
            Raylib.DrawCircleLinesV(sim.Baldwin.Position, 160f, new Color((byte)218, (byte)165, (byte)32, (byte)175));
        }
        // Аура моральной стойкости вокруг ставки Саладина (175px)
        if (sim.Saladin.IsAlive && !sim.Saladin.IsRouting)
        {
            Raylib.DrawCircleLinesV(sim.Saladin.Position, 185f, new Color((byte)20, (byte)195, (byte)95, (byte)175));
        }
        // Вечерние сумерки после 17:45 (конец преследования, марш в Рамлу)
        if (sim.ElapsedTime >= 30.0f)
        {
            float duskAlpha = Math.Clamp((sim.ElapsedTime - 30.0f) * 6f, 0f, 85f);
            Raylib.DrawRectangle((int)MapMinX, (int)MapMinY, (int)(MapMaxX - MapMinX), (int)(MapMaxY - MapMinY),
                new Color((byte)15, (byte)22, (byte)45, (byte)duskAlpha));
        }

        // Осенний ливень (косые капли дождя поверх карты)
        if (isRain)
        {
            Color rainColor = new((byte)180, (byte)210, (byte)240, (byte)115);
            int seedOffset = (int)(sim.ElapsedTime * 120f);
            var rainRng = new Random(seedOffset);
            for (int i = 0; i < 650; i++)
            {
                float rx = rainRng.Next(-1100, 5000);
                float ry = rainRng.Next((int)MapMinY + 50, 1100);
                Raylib.DrawLineV(new Vector2(rx, ry), new Vector2(rx - 8f, ry + 18f), rainColor);
            }
        }
    }

    private static void DrawRamlaCity()
    {
        const int cityW = 540;
        const int cityH = 340;
        int left = (int)(RamlaCenterX - cityW / 2f);
        int top = (int)(RamlaGateY - cityH);
        int bottom = (int)RamlaGateY;
        int cx = (int)RamlaCenterX;

        Color stoneWall = new((byte)142, (byte)130, (byte)112, (byte)255);
        Color wallShadow = new((byte)95, (byte)86, (byte)74, (byte)255);
        Color plazaStone = new((byte)196, (byte)184, (byte)162, (byte)245);
        Color roofTerracotta = new((byte)176, (byte)102, (byte)74, (byte)245);
        Color roofOchre = new((byte)188, (byte)148, (byte)104, (byte)245);
        Color citadelColor = new((byte)124, (byte)112, (byte)96, (byte)255);

        // 1. Внешний земляной вал / ров вокруг города
        Raylib.DrawRectangle(left - 18, top - 18, cityW + 36, cityH + 36, new Color((byte)132, (byte)124, (byte)106, (byte)140));

        // 2. Мощёная городская территория
        Raylib.DrawRectangle(left, top, cityW, cityH, plazaStone);

        // 3. Городские кварталы с черепичными крышами и центральная площадь
        var rng = new Random(1177);
        for (int qx = left + 26; qx <= left + cityW - 55; qx += 34)
        {
            for (int qy = top + 28; qy <= bottom - 45; qy += 28)
            {
                if (Math.Abs(qx - cx) < 130 && qy > top + 90)
                    continue;

                int w = rng.Next(20, 28);
                int h = rng.Next(16, 23);
                Color roof = rng.NextDouble() < 0.6 ? roofTerracotta : roofOchre;
                Raylib.DrawRectangle(qx + 2, qy + 2, w, h, wallShadow);
                Raylib.DrawRectangle(qx, qy, w, h, roof);
            }
        }

        // 4. Внутренняя цитадель и Белая башня Рамлы
        Raylib.DrawRectangle(cx - 55, top + 18, 110, 62, citadelColor);
        Raylib.DrawRectangleLines(cx - 55, top + 18, 110, 62, wallShadow);
        Raylib.DrawRectangle(cx - 14, top + 28, 28, 28, new Color((byte)235, (byte)228, (byte)214, (byte)255));
        Raylib.DrawRectangleLines(cx - 14, top + 28, 28, 28, wallShadow);

        // 5. Мощные крепостные стены по периметру
        const int wallThick = 14;
        Raylib.DrawRectangle(left - wallThick, top - wallThick, cityW + wallThick * 2, wallThick, stoneWall);
        Raylib.DrawRectangle(left - wallThick, top - wallThick, wallThick, cityH + wallThick * 2, stoneWall);
        Raylib.DrawRectangle(left + cityW, top - wallThick, wallThick, cityH + wallThick * 2, stoneWall);

        // Южная стена с Южными воротами (ширина проезда 96px)
        int gateHalf = 48;
        Raylib.DrawRectangle(left - wallThick, bottom, (cx - gateHalf) - (left - wallThick), wallThick, stoneWall);
        Raylib.DrawRectangle(cx + gateHalf, bottom, (left + cityW + wallThick) - (cx + gateHalf), wallThick, stoneWall);

        // Предвратное укрепление (барбакан) вдоль дороги
        Raylib.DrawRectangle(cx - gateHalf - 10, bottom + wallThick, 10, 32, stoneWall);
        Raylib.DrawRectangle(cx + gateHalf, bottom + wallThick, 10, 32, stoneWall);

        // 6. Бастионы и башни по стенам
        for (int bx = left; bx <= left + cityW; bx += 90)
        {
            Raylib.DrawCircle(bx, top - wallThick / 2, 13f, wallShadow);
            Raylib.DrawCircle(bx, top - wallThick / 2, 10f, stoneWall);

            if (Math.Abs(bx - cx) > gateHalf + 15)
            {
                Raylib.DrawCircle(bx, bottom + wallThick / 2, 13f, wallShadow);
                Raylib.DrawCircle(bx, bottom + wallThick / 2, 10f, stoneWall);
            }
        }
        for (int by = top + 85; by < bottom; by += 85)
        {
            Raylib.DrawCircle(left - wallThick / 2, by, 12f, stoneWall);
            Raylib.DrawCircle(left + cityW + wallThick / 2, by, 12f, stoneWall);
        }
        // Двойные надвратные башни Южных ворот
        Raylib.DrawCircle(cx - gateHalf - 4, bottom + 6, 16f, wallShadow);
        Raylib.DrawCircle(cx - gateHalf - 4, bottom + 6, 13f, stoneWall);
        Raylib.DrawCircle(cx + gateHalf + 4, bottom + 6, 16f, wallShadow);
        Raylib.DrawCircle(cx + gateHalf + 4, bottom + 6, 13f, stoneWall);
    }
    public static void Unload()
    {
        if (_bakedMapTexture.HasValue)
        {
            Raylib.UnloadTexture(_bakedMapTexture.Value);
            _bakedMapTexture = null;
        }
    }
}