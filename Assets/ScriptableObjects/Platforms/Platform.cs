using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewPlatform", menuName = "Car Company/Platform")]
public class Platform : ScriptableObject
{
    [Header("Основные параметры")]
    public string platformName;
    [TextArea] public string description;
    public PlatformType type;

    [Header("Время разработки (мес. для каждого уровня)")]
    public int[] monthsForLevel = { 6, 9, 13, 18, 24 };

    [Header("Разработка (уровни 0–5)")]
    public int currentLevel = 0;
    public int maxLevel = 5;
    public int[] developmentCosts = { 5000, 12000, 25000, 50000, 100000 };

    [Header("Бонусы по уровням (индекс = уровень-1)")]
    public float[] productionDiscount = { 0.10f, 0.15f, 0.20f, 0.25f, 0.30f };
    public float[] tuningSpeedBonus   = { 0.00f, 0.05f, 0.10f, 0.15f, 0.20f };
    public float[] winterDemandBonus  = { 0.00f, 0.05f, 0.10f, 0.15f, 0.20f };

    [Header("Уникальный бонус платформы")]
    public PlatformBonusType bonusType = PlatformBonusType.None;
    [Tooltip("Сила бонуса в долях: 0.1 = −10% к деталям / +10% к зимнему спросу и т.п.")]
    public float bonusValue = 0.05f;

    [Header("Совместимые типы машин")]
    public CarType[] compatibleTypes;

    [Header("Модельный ряд (экономия масштаба)")]
    public List<CarBlueprint> registeredModels = new List<CarBlueprint>();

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

    // ==== НОВОЕ: модельный ряд и экономия масштаба ====
    public int RegisteredModelsCount => registeredModels != null ? registeredModels.Count : 0;

    /// <summary>Скидка за количество моделей на платформе: 2→5%, 3→10%, 4→15%, 5+→20%.</summary>
    public float ScaleDiscount
    {
        get
        {
            int n = RegisteredModelsCount;
            switch (n)
            {
                case 0:
                case 1: return 0f;
                case 2: return 0.05f;
                case 3: return 0.10f;
                case 4: return 0.15f;
                default: return 0.20f;
            }
        }
    }

    /// <summary>Пустой compatibleTypes = разрешены все типы кузова.</summary>
    public bool IsTypeCompatible(CarBlueprint car)
    {
        if (car == null) return false;
        if (compatibleTypes == null || compatibleTypes.Length == 0) return true;
        if (car.carType == null) return true;
        return System.Array.IndexOf(compatibleTypes, car.carType) >= 0;
    }


    /// <summary>Сколько месяцев займёт следующая разработка.</summary>
    public int GetMonthsForNextLevel()
    {
        if (currentLevel >= maxLevel) return 0;
        if (monthsForLevel != null && currentLevel < monthsForLevel.Length)
            return monthsForLevel[currentLevel];
        return 6 + currentLevel * 3; // fallback
    }

    public bool CanAddModel(CarBlueprint car)
        => car != null && registeredModels != null && !registeredModels.Contains(car) && IsTypeCompatible(car);

    public void RegisterModel(CarBlueprint car)
    {
        if (!CanAddModel(car)) return;
        registeredModels.Add(car);
        usedModelsCount = registeredModels.Count;
    }

    public void UnregisterModel(CarBlueprint car)
    {
        if (car == null || registeredModels == null) return;
        registeredModels.Remove(car);
        usedModelsCount = registeredModels.Count;
    }
}

public enum PlatformType { City, Offroad, Sport, Truck }

public enum PlatformBonusType
{
    None,
    PartsCostDiscount,   // скидка на детали
    WinterHandling,      // зимняя управляемость (+ зимний спрос)
    Reliability,         // надёжность (+ к рейтингу)
    EVRange,             // запас хода EV (применяется при создании модели)
    ResaleValue          // остаточная стоимость при продаже
}
