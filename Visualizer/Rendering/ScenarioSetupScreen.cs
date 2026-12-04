using System.Numerics;
using Raylib_cs;

namespace Montgisard;

public class ScenarioSetupScreen
{
    private class NumericField
    {
        public string Label { get; init; } = "";
        public string Buffer { get; set; } = "";
        public Func<ScenarioConfig, int> Getter { get; init; } = null!;
        public Action<ScenarioConfig, int> Setter { get; init; } = null!;
        public int Step { get; init; } = 50;
        public int MinValue { get; init; } = 0;
        public int MaxValue { get; init; } = 50000;
    }

    private class SliderField
    {
        public string Label { get; init; } = "";
        public string Unit { get; init; } = "";
        public string Format { get; init; } = "F2";
        public Func<ScenarioConfig, float> Getter { get; init; } = null!;
        public Action<ScenarioConfig, float> Setter { get; init; } = null!;
        public float MinValue { get; init; }
        public float MaxValue { get; init; }
    }

    private int _activeTab;
    private readonly NumericField _seedField;
    private readonly List<NumericField> _crusaderFields;
    private readonly List<NumericField> _ayyubidFields;
    private readonly List<SliderField> _physicsSliders;

    private NumericField? _focusedField;
    private SliderField? _draggingSlider;
    private bool _weatherDropdownOpen;

    public ScenarioSetupScreen(ScenarioConfig config)
    {
        _seedField = new NumericField
        {
            Label = "Seed:",
            Getter = c => c.RandomSeed,
            Setter = (c, v) => c.RandomSeed = v,
            MinValue = 1,
            MaxValue = 999999999
        };

        _crusaderFields = new List<NumericField>
        {
            new() { Label = "Гвардия короля (белые):", Getter = c => c.BlessedDeathCount, Setter = (c, v) => c.BlessedDeathCount = v, Step = 10 },
            new() { Label = "Рыцари-тамплиеры:", Getter = c => c.TemplarCount, Setter = (c, v) => c.TemplarCount = v, Step = 20 },
            new() { Label = "Рыцари-госпитальеры:", Getter = c => c.HospitallerCount, Setter = (c, v) => c.HospitallerCount = v, Step = 20 },
            new() { Label = "Светские рыцари:", Getter = c => c.SecularKnightsCount, Setter = (c, v) => c.SecularKnightsCount = v, Step = 50 },
            new() { Label = "Конные туркополы:", Getter = c => c.TurcopolesCount, Setter = (c, v) => c.TurcopolesCount = v, Step = 50 },
            new() { Label = "Пехота крестоносцев:", Getter = c => c.CrusaderInfantryCount, Setter = (c, v) => c.CrusaderInfantryCount = v, Step = 200 }
        };

        _ayyubidFields = new List<NumericField>
        {
            new() { Label = "Личная гвардия Саладина:", Getter = c => c.SaladinBodyguardCount, Setter = (c, v) => c.SaladinBodyguardCount = v, Step = 100 },
            new() { Label = "Отборные мамлюки:", Getter = c => c.MamlukCavCount, Setter = (c, v) => c.MamlukCavCount = v, Step = 200 },
            new() { Label = "Конные застрельщики:", Getter = c => c.AyyubidSkirmishersCount, Setter = (c, v) => c.AyyubidSkirmishersCount = v, Step = 250 },
            new() { Label = "Пехота Айюбидов:", Getter = c => c.AyyubidInfantryCount, Setter = (c, v) => c.AyyubidInfantryCount = v, Step = 500 },
            new() { Label = "Повозки обоза:", Getter = c => c.BaggageTrainCount, Setter = (c, v) => c.BaggageTrainCount = v, Step = 50 }
        };

        _physicsSliders = new List<SliderField>
        {
            new() { Label = "Стойкость морали крестоносцев:", Unit = "x", Format = "F2", Getter = c => c.CrusaderMoraleResilience, Setter = (c, v) => c.CrusaderMoraleResilience = v, MinValue = 0.2f, MaxValue = 2.5f },
            new() { Label = "Стойкость морали Айюбидов:", Unit = "x", Format = "F2", Getter = c => c.AyyubidMoraleResilience, Setter = (c, v) => c.AyyubidMoraleResilience = v, MinValue = 0.2f, MaxValue = 2.5f },
            new() { Label = "Температура воздуха:", Unit = " °C", Format = "F1", Getter = c => c.AmbientTemperatureCelsius, Setter = (c, v) => c.AmbientTemperatureCelsius = v, MinValue = -5.0f, MaxValue = 35.0f },
            new() { Label = "Задержка реакции колонны Саладина:", Unit = " с", Format = "F1", Getter = c => c.CommandDelaySeconds, Setter = (c, v) => c.CommandDelaySeconds = v, MinValue = 0.0f, MaxValue = 8.0f },
            new() { Label = "Скорость переправы через вади:", Unit = "x", Format = "F2", Getter = c => c.RiverCrossingPenalty, Setter = (c, v) => c.RiverCrossingPenalty = v, MinValue = 0.15f, MaxValue = 1.0f },
            new() { Label = "Растянутость походной колонны:", Unit = " px", Format = "F0", Getter = c => c.ColumnStretchLength, Setter = (c, v) => c.ColumnStretchLength = v, MinValue = 400f, MaxValue = 1500f }
        };

        SyncBuffersFromConfig(config);
    }

    public void SyncBuffersFromConfig(ScenarioConfig config)
    {
        _seedField.Buffer = _seedField.Getter(config).ToString();
        foreach (var f in _crusaderFields) f.Buffer = f.Getter(config).ToString();
        foreach (var f in _ayyubidFields) f.Buffer = f.Getter(config).ToString();
    }

    public int UpdateAndDraw(Font font, ScenarioConfig config, bool canClose)
    {
        int screenW = Raylib.GetScreenWidth();
        int screenH = Raylib.GetScreenHeight();

        Raylib.DrawRectangle(0, 0, screenW, screenH, new Color((byte)14, (byte)16, (byte)22, (byte)215));

        const int panelW = 940;
        const int panelH = 660;
        int panelX = (screenW - panelW) / 2;
        int panelY = (screenH - panelH) / 2;

        Raylib.DrawRectangle(panelX, panelY, panelW, panelH, new Color((byte)24, (byte)27, (byte)35, (byte)255));
        Raylib.DrawRectangleLines(panelX, panelY, panelW, panelH, new Color((byte)185, (byte)155, (byte)95, (byte)230));

        Vector2 mouse = Raylib.GetMousePosition();
        bool leftClick = Raylib.IsMouseButtonPressed(MouseButton.Left);
        bool leftDown = Raylib.IsMouseButtonDown(MouseButton.Left);

        if (!leftDown)
            _draggingSlider = null;

        if (canClose)
        {
            Rectangle closeBtn = new(panelX + panelW - 44, panelY + 12, 32, 32);
            bool hoverClose = Raylib.CheckCollisionPointRec(mouse, closeBtn);
            Raylib.DrawRectangleRec(closeBtn, hoverClose ? new Color((byte)170, (byte)45, (byte)45, (byte)255) : new Color((byte)48, (byte)52, (byte)64, (byte)255));
            Raylib.DrawRectangleLinesEx(closeBtn, 1f, Color.LightGray);
            Raylib.DrawTextEx(font, "X", new Vector2(closeBtn.X + 10, closeBtn.Y + 6), 18, 1, Color.White);

            if (leftClick && hoverClose)
                return -1;
        }

        string title = "БИТВА ПРИ МОНЖИЗАРЕ";
        string subtitle = "25 ноября 1177 года, 14:00";

        Vector2 titleSize = Raylib.MeasureTextEx(font, title, 30, 1);
        Vector2 subSize = Raylib.MeasureTextEx(font, subtitle, 20, 1);

        Raylib.DrawTextEx(font, title, new Vector2(panelX + (panelW - titleSize.X) / 2f, panelY + 18), 30, 1, Color.Gold);
        Raylib.DrawTextEx(font, subtitle, new Vector2(panelX + (panelW - subSize.X) / 2f, panelY + 52), 20, 1, Color.LightGray);

        int tabY = panelY + 86;
        Rectangle tab0 = new(panelX + 36, tabY, 425, 36);
        Rectangle tab1 = new(panelX + 479, tabY, 425, 36);

        DrawTabButton(font, tab0, "1. Состав войск и погода", _activeTab == 0, mouse);
        DrawTabButton(font, tab1, "2. Физика, мораль и климат", _activeTab == 1, mouse);

        if (leftClick && !_weatherDropdownOpen)
        {
            if (Raylib.CheckCollisionPointRec(mouse, tab0)) { _activeTab = 0; _focusedField = null; }
            else if (Raylib.CheckCollisionPointRec(mouse, tab1)) { _activeTab = 1; _focusedField = null; }
        }

        if (_activeTab == 0)
            DrawArmiesTab(font, config, panelX, panelY, panelW, mouse, leftClick);
        else
            DrawPhysicsTab(font, config, panelX, panelY, panelW, mouse, leftClick, leftDown);

        int btnY = panelY + panelH - 64;
        Rectangle defaultBtn = new(panelX + panelW / 2f - 235, btnY, 210, 44);
        Rectangle okBtn = new(panelX + panelW / 2f + 25, btnY, 210, 44);

        bool hoverDefault = Raylib.CheckCollisionPointRec(mouse, defaultBtn);
        bool hoverOk = Raylib.CheckCollisionPointRec(mouse, okBtn);

        Raylib.DrawRectangleRec(defaultBtn, hoverDefault ? new Color((byte)65, (byte)72, (byte)88, (byte)255) : new Color((byte)45, (byte)50, (byte)62, (byte)255));
        Raylib.DrawRectangleLinesEx(defaultBtn, 1.5f, Color.LightGray);
        Raylib.DrawTextEx(font, "По умолчанию", new Vector2(defaultBtn.X + 42, defaultBtn.Y + 12), 19, 1, Color.White);

        Raylib.DrawRectangleRec(okBtn, hoverOk ? new Color((byte)45, (byte)155, (byte)85, (byte)255) : new Color((byte)32, (byte)125, (byte)68, (byte)255));
        Raylib.DrawRectangleLinesEx(okBtn, 1.5f, new Color((byte)120, (byte)245, (byte)160, (byte)255));
        Raylib.DrawTextEx(font, "ОК (Начать бой)", new Vector2(okBtn.X + 34, okBtn.Y + 12), 19, 1, Color.White);

        if (leftClick && !_weatherDropdownOpen)
        {
            if (hoverDefault)
            {
                var defaults = new ScenarioConfig();
                config.RandomSeed = defaults.RandomSeed;
                config.Weather = defaults.Weather;
                config.CrusaderMoraleResilience = defaults.CrusaderMoraleResilience;
                config.AyyubidMoraleResilience = defaults.AyyubidMoraleResilience;
                config.AmbientTemperatureCelsius = defaults.AmbientTemperatureCelsius;
                config.CommandDelaySeconds = defaults.CommandDelaySeconds;
                config.RiverCrossingPenalty = defaults.RiverCrossingPenalty;
                config.ColumnStretchLength = defaults.ColumnStretchLength;

                foreach (var f in _crusaderFields) f.Setter(config, f.Getter(defaults));
                foreach (var f in _ayyubidFields) f.Setter(config, f.Getter(defaults));
                SyncBuffersFromConfig(config);
                _focusedField = null;
            }
            else if (hoverOk)
            {
                CommitAllBuffers(config);
                return 1;
            }
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            CommitAllBuffers(config);
            return 1;
        }
        return 0;
    }
    private void DrawArmiesTab(Font font, ScenarioConfig config, int panelX, int panelY, int panelW, Vector2 mouse, bool leftClick)
    {
        if (_focusedField != null)
        {
            int maxLen = _focusedField == _seedField ? 9 : 6;
            int key = Raylib.GetCharPressed();
            while (key > 0)
            {
                if (key >= '0' && key <= '9' && _focusedField.Buffer.Length < maxLen)
                {
                    if (_focusedField.Buffer == "0") _focusedField.Buffer = "";
                    _focusedField.Buffer += (char)key;
                    ApplyBufferToConfig(_focusedField, config);
                }
                key = Raylib.GetCharPressed();
            }
            if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && _focusedField.Buffer.Length > 0)
            {
                _focusedField.Buffer = _focusedField.Buffer[..^1];
                ApplyBufferToConfig(_focusedField, config);
            }
        }
        int topControlsY = panelY + 138;
        int seedX = panelX + 585;
        Raylib.DrawTextEx(font, "Seed (сид):", new Vector2(seedX, topControlsY + 8), 19, 1, Color.White);
        Rectangle seedBox = new(seedX + 115, topControlsY, 135, 36);
        bool seedFocused = _focusedField == _seedField;
        bool hoverSeed = Raylib.CheckCollisionPointRec(mouse, seedBox);
        Raylib.DrawRectangleRec(seedBox, seedFocused ? new Color((byte)48, (byte)55, (byte)72, (byte)255) : new Color((byte)32, (byte)35, (byte)44, (byte)255));
        Raylib.DrawRectangleLinesEx(seedBox, 1.5f, seedFocused ? Color.Gold : (hoverSeed ? Color.SkyBlue : Color.Gray));
        string seedDisplay = seedFocused ? $"{_seedField.Buffer}" : _seedField.Buffer;
        Raylib.DrawTextEx(font, seedDisplay, new Vector2(seedBox.X + 12, seedBox.Y + 8), 18, 1, Color.White);
        if (leftClick && !_weatherDropdownOpen)
        {
            if (hoverSeed) _focusedField = _seedField;
            else if (seedFocused)
            {
                if (string.IsNullOrWhiteSpace(_seedField.Buffer)) _seedField.Buffer = "1177";
                ApplyBufferToConfig(_seedField, config);
                _focusedField = null;
            }
        }
        int colStartY = panelY + 194;
        int leftColX = panelX + 36;
        int rightColX = panelX + panelW / 2 + 20;
        Raylib.DrawTextEx(font, "АРМИЯ БАЛДУИНА IV (Крестоносцы)", new Vector2(leftColX, colStartY), 19, 1, new Color((byte)255, (byte)115, (byte)115, (byte)255));
        Raylib.DrawTextEx(font, "АРМИЯ САЛАДИНА (Айюбиды)", new Vector2(rightColX, colStartY), 19, 1, new Color((byte)115, (byte)235, (byte)155, (byte)255));
        int crusaderTotal = 1;
        for (int i = 0; i < _crusaderFields.Count; i++)
        {
            int rowY = colStartY + 34 + i * 44;
            DrawNumericRow(font, _crusaderFields[i], config, leftColX, rowY, mouse, leftClick && !_weatherDropdownOpen);
            crusaderTotal += _crusaderFields[i].Getter(config);
        }
        int ayyubidTotal = 1;
        for (int i = 0; i < _ayyubidFields.Count; i++)
        {
            int rowY = colStartY + 34 + i * 44;
            DrawNumericRow(font, _ayyubidFields[i], config, rightColX, rowY, mouse, leftClick && !_weatherDropdownOpen);
            ayyubidTotal += _ayyubidFields[i].Getter(config);
        }
        int totalY = colStartY + 34 + 6 * 44 + 8;
        Raylib.DrawTextEx(font, $"Всего воинов (+король): {crusaderTotal}", new Vector2(leftColX, totalY), 18, 1, new Color((byte)255, (byte)185, (byte)150, (byte)255));
        Raylib.DrawTextEx(font, $"Всего воинов (+султан): {ayyubidTotal}", new Vector2(rightColX, totalY), 18, 1, new Color((byte)165, (byte)245, (byte)185, (byte)255));
        Raylib.DrawTextEx(font, "Погода:", new Vector2(panelX + 85, topControlsY + 8), 19, 1, Color.White);
        Rectangle weatherBox = new(panelX + 170, topControlsY, 340, 36);
        bool hoverWeather = Raylib.CheckCollisionPointRec(mouse, weatherBox);
        string currentWeatherLabel = config.Weather == WeatherType.AutumnRain
        ? "Осенний ливень и холод"
        : "Ясно (сухой грунт)";
        Raylib.DrawRectangleRec(weatherBox, hoverWeather ? new Color((byte)52, (byte)58, (byte)72, (byte)255) : new Color((byte)38, (byte)42, (byte)54, (byte)255));
        Raylib.DrawRectangleLinesEx(weatherBox, 1.5f, _weatherDropdownOpen ? Color.Gold : Color.SkyBlue);
        Raylib.DrawTextEx(font, $"{currentWeatherLabel}   v", new Vector2(weatherBox.X + 14, weatherBox.Y + 8), 18, 1, Color.White);
        if (_weatherDropdownOpen)
        {
            Rectangle optRain = new(weatherBox.X, weatherBox.Y + 38, weatherBox.Width, 34);
            Rectangle optClear = new(weatherBox.X, weatherBox.Y + 72, weatherBox.Width, 34);
            Raylib.DrawRectangleRec(optRain, Raylib.CheckCollisionPointRec(mouse, optRain) ? new Color((byte)65, (byte)78, (byte)102, (byte)255) : new Color((byte)32, (byte)36, (byte)46, (byte)255));
            Raylib.DrawRectangleLinesEx(optRain, 1f, Color.Gray);
            Raylib.DrawTextEx(font, "Осенний ливень и холод", new Vector2(optRain.X + 14, optRain.Y + 7), 18, 1, Color.White);
            Raylib.DrawRectangleRec(optClear, Raylib.CheckCollisionPointRec(mouse, optClear) ? new Color((byte)65, (byte)78, (byte)102, (byte)255) : new Color((byte)32, (byte)36, (byte)46, (byte)255));
            Raylib.DrawRectangleLinesEx(optClear, 1f, Color.Gray);
            Raylib.DrawTextEx(font, "Ясно (сухой грунт)", new Vector2(optClear.X + 14, optClear.Y + 7), 18, 1, Color.White);
            if (leftClick)
            {
                if (Raylib.CheckCollisionPointRec(mouse, optRain))
                {
                    config.Weather = WeatherType.AutumnRain;
                    config.AmbientTemperatureCelsius = 8.0f;
                }
                else if (Raylib.CheckCollisionPointRec(mouse, optClear))
                {
                    config.Weather = WeatherType.Clear;
                    config.AmbientTemperatureCelsius = 24.0f;
                }
                _weatherDropdownOpen = false;
            }
        }
        else if (leftClick && hoverWeather)
        {
            _weatherDropdownOpen = true;
            _focusedField = null;
        }
    }
    private void DrawPhysicsTab(Font font, ScenarioConfig config, int panelX, int panelY, int panelW, Vector2 mouse, bool leftClick, bool leftDown)
    {
        int startY = panelY + 146;
        int leftX = panelX + 55;
        int trackX = panelX + 430;
        int trackW = 360;
        Raylib.DrawTextEx(font, "ТОНКАЯ НАСТРОЙКА МОРАЛИ, КЛИМАТА И ТАКТИЧЕСКИХ ПАРАМЕТРОВ", new Vector2(leftX, startY), 19, 1, Color.SkyBlue);
        for (int i = 0; i < _physicsSliders.Count; i++)
        {
            var slider = _physicsSliders[i];
            int rowY = startY + 46 + i * 62;
            Raylib.DrawTextEx(font, slider.Label, new Vector2(leftX, rowY + 4), 18, 1, Color.White);
            Rectangle trackRect = new(trackX, rowY + 10, trackW, 8);
            Rectangle hitRect = new(trackX - 10, rowY, trackW + 20, 28);
            if (leftClick && Raylib.CheckCollisionPointRec(mouse, hitRect))
                _draggingSlider = slider;
            if (_draggingSlider == slider && leftDown)
            {
                float t = Math.Clamp((mouse.X - trackX) / trackW, 0f, 1f);
                float newVal = slider.MinValue + t * (slider.MaxValue - slider.MinValue);
                slider.Setter(config, newVal);
            }
            float currentVal = slider.Getter(config);
            float norm = Math.Clamp((currentVal - slider.MinValue) / (slider.MaxValue - slider.MinValue), 0f, 1f);
            float knobX = trackX + norm * trackW;
            Raylib.DrawRectangleRec(trackRect, new Color((byte)55, (byte)62, (byte)78, (byte)255));
            Raylib.DrawRectangle(trackX, rowY + 10, (int)(norm * trackW), 8, new Color((byte)215, (byte)175, (byte)85, (byte)255));
            bool active = _draggingSlider == slider || Raylib.CheckCollisionPointRec(mouse, hitRect);
            Raylib.DrawCircle((int)knobX, rowY + 14, active ? 10f : 8f, active ? Color.Gold : Color.White);
            string valStr = currentVal.ToString(slider.Format) + slider.Unit;
            Raylib.DrawTextEx(font, valStr, new Vector2(trackX + trackW + 22, rowY + 4), 18, 1, Color.Gold);
        }
    }
    private static void DrawTabButton(Font font, Rectangle rect, string text, bool isActive, Vector2 mouse)
    {
        bool hover = Raylib.CheckCollisionPointRec(mouse, rect);
        Color bg = isActive
        ? new Color((byte)52, (byte)62, (byte)82, (byte)255)
        : (hover ? new Color((byte)40, (byte)46, (byte)60, (byte)255) : new Color((byte)30, (byte)34, (byte)44, (byte)255));
        Raylib.DrawRectangleRec(rect, bg);
        Raylib.DrawRectangleLinesEx(rect, isActive ? 2f : 1f, isActive ? Color.Gold : Color.Gray);
        Vector2 sz = Raylib.MeasureTextEx(font, text, 18, 1);
        Raylib.DrawTextEx(font, text, new Vector2(rect.X + (rect.Width - sz.X) / 2f, rect.Y + 9), 18, 1, isActive ? Color.Gold : Color.LightGray);
    }
    private void DrawNumericRow(Font font, NumericField field, ScenarioConfig config, int x, int y, Vector2 mouse, bool leftClick)
    {
        Raylib.DrawTextEx(font, field.Label, new Vector2(x, y + 7), 17, 1, Color.LightGray);
        Rectangle minusBtn = new(x + 225, y, 30, 32);
        Rectangle inputBox = new(x + 260, y, 95, 32);
        Rectangle plusBtn = new(x + 360, y, 30, 32);
        bool isFocused = _focusedField == field;
        bool hoverMinus = Raylib.CheckCollisionPointRec(mouse, minusBtn);
        bool hoverInput = Raylib.CheckCollisionPointRec(mouse, inputBox);
        bool hoverPlus = Raylib.CheckCollisionPointRec(mouse, plusBtn);
        Raylib.DrawRectangleRec(minusBtn, hoverMinus ? new Color((byte)75, (byte)80, (byte)95, (byte)255) : new Color((byte)45, (byte)48, (byte)58, (byte)255));
        Raylib.DrawRectangleLinesEx(minusBtn, 1f, Color.Gray);
        Raylib.DrawTextEx(font, "-", new Vector2(minusBtn.X + 11, minusBtn.Y + 6), 18, 1, Color.White);
        Raylib.DrawRectangleRec(inputBox, isFocused ? new Color((byte)48, (byte)55, (byte)72, (byte)255) : new Color((byte)32, (byte)35, (byte)44, (byte)255));
        Raylib.DrawRectangleLinesEx(inputBox, 1.5f, isFocused ? Color.Gold : (hoverInput ? Color.SkyBlue : Color.Gray));
        string displayText = isFocused ? $"{field.Buffer}_" : field.Buffer;
        Raylib.DrawTextEx(font, displayText, new Vector2(inputBox.X + 10, inputBox.Y + 7), 18, 1, Color.White);
        Raylib.DrawRectangleRec(plusBtn, hoverPlus ? new Color((byte)75, (byte)80, (byte)95, (byte)255) : new Color((byte)45, (byte)48, (byte)58, (byte)255));
        Raylib.DrawRectangleLinesEx(plusBtn, 1f, Color.Gray);
        Raylib.DrawTextEx(font, "+", new Vector2(plusBtn.X + 9, plusBtn.Y + 6), 18, 1, Color.White);
        if (leftClick)
        {
            if (hoverInput) _focusedField = field;
            else if (hoverMinus)
            {
                int val = Math.Max(field.MinValue, field.Getter(config) - field.Step);
                field.Setter(config, val);
                field.Buffer = val.ToString();
                _focusedField = null;
            }
            else if (hoverPlus)
            {
                int val = Math.Min(field.MaxValue, field.Getter(config) + field.Step);
                field.Setter(config, val);
                field.Buffer = val.ToString();
                _focusedField = null;
            }
            else if (isFocused)
            {
                ApplyBufferToConfig(field, config);
                _focusedField = null;
            }
        }
    }
    private static void ApplyBufferToConfig(NumericField field, ScenarioConfig config)
    {
        if (int.TryParse(field.Buffer, out int parsed))
            field.Setter(config, Math.Clamp(parsed, field.MinValue, field.MaxValue));
        else
            field.Setter(config, field.MinValue);
    }
    private void CommitAllBuffers(ScenarioConfig config)
    {
        if (string.IsNullOrWhiteSpace(_seedField.Buffer))
            _seedField.Buffer = "1177";
        ApplyBufferToConfig(_seedField, config);
        _seedField.Buffer = _seedField.Getter(config).ToString();
        foreach (var f in _crusaderFields)
        {
            ApplyBufferToConfig(f, config);
            f.Buffer = f.Getter(config).ToString();
        }
        foreach (var f in _ayyubidFields)
        {
            ApplyBufferToConfig(f, config);
            f.Buffer = f.Getter(config).ToString();
        }
    }
}