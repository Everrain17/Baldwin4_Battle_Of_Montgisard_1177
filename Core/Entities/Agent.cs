using System.Numerics;

namespace Montgisard;

public enum DeathCause
{
    None,
    Combat,      // В бою (клинок, копьё, таран)
    CrowdCrush,  // Давка в панике (у обоза, брода, под копытами)
    Drowning,    // Утопление в глубоком русле реки
    Hypothermia  // Переохлаждение и истощение в осенний ливень
}

public class Agent
{
    public int Id { get; init; }
    public Faction Faction { get; init; }
    public UnitType Type { get; init; }
    public UnitStats Stats { get; init; } = null!;

    public Vector2 Position;
    public Vector2 Velocity;

    public float CurrentHp;
    public float CurrentMorale;
    public float ReactionTimer;
    public float AttackTimer;
    public bool IsRouting;
    public DeathCause CauseOfDeath { get; set; } = DeathCause.None;

    // Туман войны и осведомлённость
    public bool IsAlerted;
    public Vector2 LastKnownEnemyPos;
    public bool IsVisibleToCrusaders;
    public bool IsVisibleToAyyubids;

    public float ChargeMomentum;

    // =========================================================================
    // КЭШ СЕНСОРОВ КАДРА (заполняется параллельно за 1 проход по SpatialGrid)
    // =========================================================================
    public Agent? CachedNearestEnemy;
    public float CachedNearestEnemyDistSq;
    public Vector2 CachedSeparation;
    public int CachedRoutingAllies;
    public int CachedEnemiesNearby;
    public bool CachedHeardAlert;
    public Vector2 CachedAlertPos;
    public float CachedCrowdMass;
    public bool CachedHasHeavyObstacle;

    // Буфер двойной буферизации позиции/скорости для потокобезопасного чтения соседями
    public Vector2 NextPosition;
    public Vector2 NextVelocity;

    public bool IsAlive => CurrentHp > 0f;
    public bool IsLeader => Type == UnitType.BaldwinIV || Type == UnitType.Saladin;

    public bool IsHeavyCavalry => Type is UnitType.BaldwinIV or UnitType.BlessedDeathGuard
        or UnitType.TemplarKnight or UnitType.HospitallerKnight or UnitType.SecularKnight
        or UnitType.Saladin or UnitType.SaladinBodyguard or UnitType.MamlukHeavyCav;
}
