using UnityEngine;

[CreateAssetMenu(fileName = "NewPlatform", menuName = "Car Company/Platform")]
public class Platform : ScriptableObject
{
    [Header("Основные параметры")]
    public string platformName;
    [TextArea] public string description;
    public PlatformType type;

    [Header("Разработка (уровни 0–5)")]
    public int currentLevel = 0;
    public int maxLevel = 5;
    public int[] developmentCosts = { 5000, 12000, 25000, 50000, 100000 };

    [Header("Бонусы по уровням (индекс = уровень-1)")]
    public float[] productionDiscount = { 0.10f, 0.15f, 0.20f, 0.25f, 0.30f };
    public float[] tuningSpeedBonus   = { 0.00f, 0.05f, 0.10f, 0.15f, 0.20f };
    public float[] winterDemandBonus  = { 0.00f, 0.05f, 0.10f, 0.15f, 0.20f };

    [Header("Совместимые типы машин")]
    public CarType[] compatibleTypes;

    [Header("Статус")]
    public int usedModelsCount;

    public bool isDeveloped => currentLevel > 0;
    public float CurrentDiscount => currentLevel > 0 && currentLevel - 1 < productionDiscount.Length
        ? productionDiscount[currentLevel - 1] : 0f;
    public float CurrentTuningBonus => currentLevel > 0 && currentLevel - 1 < tuningSpeedBonus.Length
        ? tuningSpeedBonus[currentLevel - 1] : 0f;
    public float CurrentWinterBonus => currentLevel > 0 && currentLevel - 1 < winterDemandBonus.Length
        ? winterDemandBonus[currentLevel - 1] : 0f;
    public int NextLevelCost => currentLevel < maxLevel && currentLevel < developmentCosts.Length
        ? developmentCosts[currentLevel] : -1;
}

public enum PlatformType { City, Offroad, Sport, Truck }