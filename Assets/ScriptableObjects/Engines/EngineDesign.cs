using UnityEngine;

[CreateAssetMenu(fileName = "NewEngine", menuName = "Car Company/Engine Design")]
public class EngineDesign : ScriptableObject
{
    [Header("Основные параметры")]
    public string engineName = "Новый двигатель";
    [TextArea] public string description = "Собственная разработка";
    public EngineType type = EngineType.Petrol;

    [Header("Разработка (уровни 0–5)")]
    public int currentLevel = 0;
    public int maxLevel = 5;
    public int[] developmentCosts = { 3000, 8000, 18000, 40000, 80000 };

    [Header("Бонусы по уровням (индекс = уровень-1)")]
    public float[] powerBonus       = { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
    public float[] economyBonus     = { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
    public float[] reliabilityBonus = { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };

    [Header("Экономика")]
    public float baseProductionCost = 50f;

    // ---- Свойства ----
    public bool isDeveloped => currentLevel > 0;

    public float CurrentPowerBonus => currentLevel > 0 && currentLevel - 1 < powerBonus.Length
        ? powerBonus[currentLevel - 1] : 0f;

    public float CurrentEconomyBonus => currentLevel > 0 && currentLevel - 1 < economyBonus.Length
        ? economyBonus[currentLevel - 1] : 0f;

    public float CurrentReliabilityBonus => currentLevel > 0 && currentLevel - 1 < reliabilityBonus.Length
        ? reliabilityBonus[currentLevel - 1] : 0f;

    public int NextLevelCost => currentLevel < maxLevel && currentLevel < developmentCosts.Length
        ? developmentCosts[currentLevel] : -1;

    // ---- Производные бонусы для машины ----

    /// <summary>Бонус к цене машины (мощность + половина экономии).</summary>
    public float GetPriceBonus() => CurrentPowerBonus + CurrentEconomyBonus * 0.5f;

    /// <summary>Бонус к спросу (мощность + надёжность + часть экономии).</summary>
    public float GetDemandBonus() =>
        CurrentPowerBonus * 0.5f + CurrentReliabilityBonus * 0.5f + CurrentEconomyBonus * 0.3f;

    
        /// <summary>Максимально достижимый бонус к спросу по заявленным массивам бонусов.</summary>
    public float GetDemandBonusMax()
    {
        float maxP = 0f, maxE = 0f, maxR = 0f;
        if (powerBonus != null)
            foreach (var v in powerBonus) maxP = Mathf.Max(maxP, v);
        if (economyBonus != null)
            foreach (var v in economyBonus) maxE = Mathf.Max(maxE, v);
        if (reliabilityBonus != null)
            foreach (var v in reliabilityBonus) maxR = Mathf.Max(maxR, v);
        return maxP * 0.5f + maxR * 0.5f + maxE * 0.3f;
    }


    /// <summary>Стоимость производства одного двигателя с учётом уровня.</summary>
    public float GetProductionCost() => baseProductionCost * (1f + currentLevel * 0.15f);

    [Header("Время разработки (мес. для каждого уровня)")]
    public int[] monthsForLevel = { 4, 6, 9, 12, 18 };

    /// <summary>Сколько месяцев займёт следующая разработка.</summary>
    public int GetMonthsForNextLevel()
    {
        if (currentLevel >= maxLevel) return 0;
        if (monthsForLevel != null && currentLevel < monthsForLevel.Length)
            return monthsForLevel[currentLevel];
        return 4 + currentLevel * 2; // fallback
    }

    public enum EngineType { Petrol, Diesel, Hybrid, Electric }
}

[System.Serializable]
public class EngineDesignSaveData
{
    public string engineName;
    public string description;
    public int engineType;
    public int currentLevel;
    public int maxLevel;
    public int[] developmentCosts;
    public float[] powerBonus;
    public float[] economyBonus;
    public float[] reliabilityBonus;
    public float baseProductionCost;
    public int[] monthsForLevel;
}
