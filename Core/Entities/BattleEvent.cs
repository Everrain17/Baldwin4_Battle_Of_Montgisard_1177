using System.Numerics;

namespace Montgisard;

public readonly struct BattleEvent
{
    public Vector2 WorldPosition { get; init; }
    public string Message { get; init; }
    public BattleEventType Type { get; init; }
}
