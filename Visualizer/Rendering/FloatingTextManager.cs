using System.Numerics;
using Raylib_cs;

namespace Montgisard;

public class FloatingTextManager
{
    private class PopupItem
    {
        public Vector2 WorldPos;
        public string Text = "";
        public Color Color;
        public float LifeTime;
        public float MaxLifeTime;
    }

    private readonly List<PopupItem> _popups = new();

    public void AddFromEvents(List<BattleEvent> events)
    {
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            Color color = ev.Type switch
            {
                BattleEventType.BaldwinBattleCry => Color.Gold,
                BattleEventType.LeaderRouting => Color.Orange,
                BattleEventType.LeaderKilled => Color.Red,
                _ => Color.White
            };

            float duration = ev.Type == BattleEventType.LeaderKilled ? 4.5f : 2.6f;

            _popups.Add(new PopupItem
            {
                WorldPos = ev.WorldPosition,
                Text = ev.Message,
                Color = color,
                LifeTime = duration,
                MaxLifeTime = duration
            });
        }
    }

    public void Update(float dt)
    {
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            _popups[i].WorldPos.Y -= 16f * dt;
            _popups[i].LifeTime -= dt;
            if (_popups[i].LifeTime <= 0f)
                _popups.RemoveAt(i);
        }
    }

    public void Draw(Camera2D camera, Font font)
    {
        for (int i = 0; i < _popups.Count; i++)
        {
            var p = _popups[i];
            Vector2 screenPos = Raylib.GetWorldToScreen2D(p.WorldPos, camera);
            byte alpha = (byte)(255 * Math.Clamp(p.LifeTime / p.MaxLifeTime, 0f, 1f));

            Vector2 size = Raylib.MeasureTextEx(font, p.Text, 20, 1);
            Vector2 drawPos = new(screenPos.X - size.X / 2f, screenPos.Y - 26f);

            // Тень + основной текст
            Raylib.DrawTextEx(font, p.Text, drawPos + new Vector2(1, 1), 20, 1, new Color((byte)0, (byte)0, (byte)0, alpha));
            Raylib.DrawTextEx(font, p.Text, drawPos, 20, 1, new Color(p.Color.R, p.Color.G, p.Color.B, alpha));
        }
    }

    public void Clear() => _popups.Clear();
}
