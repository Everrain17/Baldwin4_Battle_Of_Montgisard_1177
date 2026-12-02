namespace Montgisard;

public static class UnitDatabase
{
    public static UnitStats GetStats(UnitType type) => type switch
    {
        // Балдуин IV: ослаблен болезнью (MaxHp = 65), но в хорошем доспехе (Armor = 0.65)
        UnitType.BaldwinIV => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 65f,
            ArmorProtection = 0.65f,
            WeaponPenetration = 0.50f,
            BaseImpact = 22f,
            AttackCooldown = 1.4f,
            ChargeMultiplier = 1.5f,
            BaseSpeed = 42f,
            BaseMorale = 100f,
            PanicResistance = 0.0f,
            AttackRange = 12f
        },


        // «Жаждущие благословенной смерти»: 100 HP, не чувствуют боли и страха, яростные удары
        UnitType.BlessedDeathGuard => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 100f,
            ArmorProtection = 0.70f,
            WeaponPenetration = 0.65f,
            BaseImpact = 38f,
            AttackCooldown = 1.0f,
            ChargeMultiplier = 2.8f,
            BaseSpeed = 76f,
            BaseMorale = 100f,
            PanicResistance = 0.0f,
            AttackRange = 12f
        },

        // Тамплиеры: тяжёлая броня (0.78) и тяжёлые копья/мечи (пробитие 0.65)
        UnitType.TemplarKnight => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 100f,
            ArmorProtection = 0.78f,
            WeaponPenetration = 0.65f,
            BaseImpact = 36f,
            AttackCooldown = 1.1f,
            ChargeMultiplier = 2.8f,
            BaseSpeed = 75f,
            BaseMorale = 98f,
            PanicResistance = 0.15f,
            AttackRange = 12f
        },

        // Госпитальеры
        UnitType.HospitallerKnight => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 100f,
            ArmorProtection = 0.76f,
            WeaponPenetration = 0.60f,
            BaseImpact = 34f,
            AttackCooldown = 1.15f,
            ChargeMultiplier = 2.6f,
            BaseSpeed = 74f,
            BaseMorale = 96f,
            PanicResistance = 0.20f,
            AttackRange = 12f
        },

        // Светские рыцари Иерусалима и Ибелина
        UnitType.SecularKnight => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 100f,
            ArmorProtection = 0.72f,
            WeaponPenetration = 0.60f,
            BaseImpact = 32f,
            AttackCooldown = 1.2f,
            ChargeMultiplier = 2.5f,
            BaseSpeed = 73f,
            BaseMorale = 90f,
            PanicResistance = 0.35f,
            AttackRange = 12f
        },

        // Туркополы: лёгкая кольчуга/стеганка (0.35), луки и сабли
        UnitType.Turcopole => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 100f,
            ArmorProtection = 0.35f,
            WeaponPenetration = 0.30f,
            BaseImpact = 20f,
            AttackCooldown = 1.3f,
            ChargeMultiplier = 1.6f,
            BaseSpeed = 88f,
            BaseMorale = 80f,
            PanicResistance = 0.55f,
            AttackRange = 45f
        },

        // Пехота крестоносцев: щиты и гамбезоны (0.40), копья (пробитие 0.45 против конницы)
        UnitType.CrusaderInfantry => new UnitStats
        {
            Type = type,
            Faction = Faction.Crusaders,
            MaxHp = 100f,
            ArmorProtection = 0.40f,
            WeaponPenetration = 0.45f,
            BaseImpact = 22f,
            AttackCooldown = 1.4f,
            ChargeMultiplier = 1.1f,
            BaseSpeed = 42f,
            BaseMorale = 78f,
            PanicResistance = 0.65f,
            AttackRange = 10f
        },

        // Саладин: 100 HP, элитный восточный доспех (0.70)
        UnitType.Saladin => new UnitStats
        {
            Type = type,
            Faction = Faction.Ayyubids,
            MaxHp = 100f,
            ArmorProtection = 0.70f,
            WeaponPenetration = 0.55f,
            BaseImpact = 28f,
            AttackCooldown = 1.2f,
            ChargeMultiplier = 1.5f,
            BaseSpeed = 80f,
            BaseMorale = 95f,
            PanicResistance = 0.20f,
            AttackRange = 12f
        },

        // Личная гвардия Саладина: ламеллярные доспехи (0.74), булавы и сабли (пробитие 0.60)
        UnitType.SaladinBodyguard => new UnitStats
        {
            Type = type,
            Faction = Faction.Ayyubids,
            MaxHp = 100f,
            ArmorProtection = 0.74f,
            WeaponPenetration = 0.60f,
            BaseImpact = 32f,
            AttackCooldown = 1.15f,
            ChargeMultiplier = 1.9f,
            BaseSpeed = 72f,
            BaseMorale = 92f,
            PanicResistance = 0.25f,
            AttackRange = 12f
        },

        // Профессиональные мамлюки
        UnitType.MamlukHeavyCav => new UnitStats
        {
            Type = type,
            Faction = Faction.Ayyubids,
            MaxHp = 100f,
            ArmorProtection = 0.65f,
            WeaponPenetration = 0.55f,
            BaseImpact = 28f,
            AttackCooldown = 1.2f,
            ChargeMultiplier = 1.8f,
            BaseSpeed = 74f,
            BaseMorale = 82f,
            PanicResistance = 0.45f,
            AttackRange = 12f
        },

        // Застрельщики и конные лучники Айюбидов: слабая броня (0.25), низкое пробитие (0.20)
        UnitType.AyyubidSkirmisher => new UnitStats
        {
            Type = type,
            Faction = Faction.Ayyubids,
            MaxHp = 100f,
            ArmorProtection = 0.25f,
            WeaponPenetration = 0.20f,
            BaseImpact = 16f,
            AttackCooldown = 1.5f,
            ChargeMultiplier = 1.2f,
            BaseSpeed = 82f,
            BaseMorale = 62f,
            PanicResistance = 0.85f,
            AttackRange = 50f
        },

        // Основные силы пехоты Айюбидов: лёгкая защита на марше (0.20)
        UnitType.AyyubidInfantry => new UnitStats
        {
            Type = type,
            Faction = Faction.Ayyubids,
            MaxHp = 100f,
            ArmorProtection = 0.20f,
            WeaponPenetration = 0.30f,
            BaseImpact = 18f,
            AttackCooldown = 1.5f,
            ChargeMultiplier = 1.0f,
            BaseSpeed = 44f,
            BaseMorale = 55f,
            PanicResistance = 1.0f,
            AttackRange = 10f
        },

        // Обоз: без брони (0.05), гибнет с одного удара
        _ => new UnitStats
        {
            Type = UnitType.BaggageTrain,
            Faction = Faction.Ayyubids,
            MaxHp = 100f,
            ArmorProtection = 0.05f,
            WeaponPenetration = 0.0f,
            BaseImpact = 0f,
            AttackCooldown = 99f,
            ChargeMultiplier = 1.0f,
            BaseSpeed = 25f,
            BaseMorale = 30f,
            PanicResistance = 1.5f,
            AttackRange = 0f
        }
    };
}
