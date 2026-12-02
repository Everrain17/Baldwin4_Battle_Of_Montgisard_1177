namespace Montgisard;

public enum BattleOutcome
{
    InProgress,
    SaladinFled_Historical,     // Исторический исход: клин прорвал центр, Саладин бежал
    SaladinKilled_TotalRout,    // Критическая победа: султан Саладин погиб
    BaldwinKilled_CrusaderLoss, // Поражение: король Балдуин IV погиб
    BothKilled_MutualAttrition, // Оба лидера погибли

    // Финальные стратегические статусы по достижении города-крепости Рамлы:
    CrusadersReachedRamla,      // Победоносные войска Балдуина IV вошли в Рамлу!
    SaladinReachedRamla         // Армия Саладина прорвалась и захватила Рамлу!
}
