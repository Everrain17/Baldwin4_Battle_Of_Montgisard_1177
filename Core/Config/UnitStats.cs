namespace Montgisard;

public class UnitStats
{
    public UnitType Type { get; set; }
    public Faction Faction { get; set; }

    public float MaxHp { get; set; } = 100f;          // Единый порог жизни (у Балдуина ниже из-за болезни)
    public float ArmorProtection { get; set; }        // Поглощение удара доспехом/щитом (0.0 .. 0.85)
    public float WeaponPenetration { get; set; }      // Пробитие брони оружием (0.0 .. 1.0)
    public float BaseImpact { get; set; }             // Базовая сила акцентированного удара
    public float AttackCooldown { get; set; }         // Пауза между ударами (в секундах)
    public float ChargeMultiplier { get; set; }       // Множитель таранного удара на разгоне

    public float BaseSpeed { get; set; }
    public float BaseMorale { get; set; }
    public float PanicResistance { get; set; }        // 0.0 = иммунитет к панике, 1.0 = обычная реакция
    public float AttackRange { get; set; }
}
