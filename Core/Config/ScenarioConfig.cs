namespace Montgisard;

public class ScenarioConfig
{
    public string Name { get; set; } = "Historical_Montgisard_1177";
    public int RandomSeed { get; set; } = 1177;

    // --- Состав армии Иерусалимского королевства (Балдуин IV) ---
    public int BlessedDeathCount { get; set; } = 50;      // Лейб-эскадрон прокажённых рыцарей
    public int TemplarCount { get; set; } = 120;          // Иерусалим + конвент Газы
    public int HospitallerCount { get; set; } = 85;       // Иоанниты
    public int SecularKnightsCount { get; set; } = 350;   // Вассалы короля + рыцари Ибелина
    public int TurcopolesCount { get; set; } = 500;       // Лёгкая кавалерия
    public int CrusaderInfantryCount { get; set; } = 2500;// Пехота

    // --- Состав армии Айюбидов (Саладин) ---
    public int SaladinBodyguardCount { get; set; } = 900; // Личная гвардия султана
    public int MamlukCavCount { get; set; } = 3500;       // Отборные мамлюки
    public int AyyubidSkirmishersCount { get; set; } = 6000; // Застрельщики и лёгкая конница
    public int AyyubidInfantryCount { get; set; } = 9600; // Основные силы (итого ~20 000)
    public int BaggageTrainCount { get; set; } = 300;     // Обоз на переправе

    // --- Факторы обстановки и рельефа ---
    public float ColumnStretchLength { get; set; } = 1900f; // Растянутость колонны Саладина на марше
    public float CommandDelaySeconds { get; set; } = 4.5f;  // Задержка реакции флангов на внезапный удар
    public float RiverCrossingPenalty { get; set; } = 0.5f; // Замедление в русле реки (вади)
    // --- Тип погоды на 25 ноября 1177 года ---
    public WeatherType Weather { get; set; } = WeatherType.AutumnRain;
    // Тонкие параметры морали и климата (вкладка 2 штабного окна)
    public float CrusaderMoraleResilience { get; set; } = 1.0f;
    public float AyyubidMoraleResilience { get; set; } = 1.0f;
    public float AmbientTemperatureCelsius { get; set; } = 8.0f; // +8°C в осенний ливень, +24°C в ясную погоду

}
