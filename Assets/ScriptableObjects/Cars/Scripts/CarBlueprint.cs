using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewCar", menuName = "Car Company/Car Blueprint")]
public class CarBlueprint : ScriptableObject
{
    [Header("Основные параметры")]
    public string carName;
    public GameObject carPrefab;
    public string transmissionType = "АКПП";
    public int basePrice;
    public int productionCost;
    public int currentLevel = 0;
    public Sprite carIcon;
    public CarRecipe recipe;
    [HideInInspector] public int finalAssemblyCostWithOptions = -1;

    public bool isElectric;
    public int currentRange;
    public int maxRange;

    [Header("Двигатель")]
    public EngineDesign engineDesign;

    [Header("Текущая конфигурация игрока")]
    public string selectedTrimName = "";
    public string selectedTransmission = "АКПП";
    public List<string> selectedOptionNames = new List<string>();

    [Header("История спроса")]
    public List<float> demandHistory = new List<float>();

    [Header("Платформа")]
    public Platform platform;

    [Header("Интерьер")]
    public InteriorConfig interiorConfig = new InteriorConfig();

    [Header("Тип автомобиля")]
    public CarType carType;

    [Header("Настройки уровней")]
    public LevelData[] levels;

    [Header("Тюнинг (макс.)")]
    public int tuningPower = 0;
    public int tuningEconomy = 0;
    public int tuningDesign = 0;
    public int tuningSafety = 0;

    [Header("Тюнинг (тек.)")]
    public int currentPower = 0;
    public int currentEconomy = 0;
    public int currentDesign = 0;
    public int currentSafety = 0;

    [Header("Цвет и тонировка")]
    public Color bodyColor = Color.white;
    public int bodyColorIndex = 0;
    public float tintLevel = 0f;
    public bool hasTint = false;

    [Header("Экономика")]
    public int currentPrice;

    [Header("Спрос (резервный)")]
    public float demandMultiplier = 1f;

    [Header("Настройки влияния новостей")]
    public DemandRange[] newsDemandRanges;
    public float newsMultiplier = 1f;

    [Header("Сезонные множители спроса (январь-декабрь)")]
    public float[] seasonalDemandMultipliers = new float[12]
    {
        1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 1.0f
    };

    public string GetDisplayName()
    {
        return currentLevel > 0 ? $"{carName} v{currentLevel + 1}" : carName;
    }

    public CarBlueprint Clone()
    {
        CarBlueprint newCar = ScriptableObject.CreateInstance<CarBlueprint>();

        newCar.carName = this.carName;
        newCar.carPrefab = this.carPrefab;
        newCar.transmissionType = this.transmissionType;
        newCar.carType = this.carType;
        newCar.platform = this.platform;
        newCar.engineDesign = this.engineDesign;
        newCar.demandHistory = new List<float>(this.demandHistory);

        // 🆕 Копируем сезонные множители (раньше терялись)
        if (this.seasonalDemandMultipliers != null)
            newCar.seasonalDemandMultipliers = (float[])this.seasonalDemandMultipliers.Clone();
        else
        {
            newCar.seasonalDemandMultipliers = new float[12];
            for (int i = 0; i < 12; i++) newCar.seasonalDemandMultipliers[i] = 1f;
        }

        newCar.interiorConfig = this.interiorConfig != null
            ? this.interiorConfig.Clone()
            : new InteriorConfig();

        newCar.basePrice = this.basePrice;
        newCar.productionCost = this.productionCost;
        newCar.currentPrice = this.currentPrice;
        newCar.currentLevel = this.currentLevel;
        newCar.tuningPower = this.tuningPower;
        newCar.tuningEconomy = this.tuningEconomy;
        newCar.tuningDesign = this.tuningDesign;
        newCar.tuningSafety = this.tuningSafety;
        newCar.currentPower = this.currentPower;
        newCar.currentEconomy = this.currentEconomy;
        newCar.currentDesign = this.currentDesign;
        newCar.currentSafety = this.currentSafety;
        newCar.bodyColor = this.bodyColor;
        newCar.bodyColorIndex = this.bodyColorIndex;
        newCar.tintLevel = this.tintLevel;
        newCar.hasTint = this.hasTint;
        newCar.carIcon = this.carIcon;
        newCar.isElectric = this.isElectric;
        newCar.currentRange = this.currentRange;
        newCar.maxRange = this.maxRange;
        newCar.demandMultiplier = this.demandMultiplier;
        newCar.newsMultiplier = this.newsMultiplier;

        if (this.newsDemandRanges != null)
        {
            newCar.newsDemandRanges = new DemandRange[this.newsDemandRanges.Length];
            for (int i = 0; i < this.newsDemandRanges.Length; i++)
                newCar.newsDemandRanges[i] = this.newsDemandRanges[i];
        }

        if (this.recipe != null)
        {
            newCar.recipe = ScriptableObject.CreateInstance<CarRecipe>();
            CopyRecipe(this.recipe, newCar.recipe);
        }

        if (this.levels != null)
        {
            newCar.levels = new LevelData[this.levels.Length];
            for (int i = 0; i < this.levels.Length; i++)
            {
                if (this.levels[i] != null)
                {
                    LevelData original = this.levels[i];
                    LevelData copy = new LevelData();
                    copy.prefab = original.prefab;
                    copy.levelPrice = original.levelPrice;
                    copy.productionCost = original.productionCost;
                    copy.demandMultiplier = original.demandMultiplier;
                    copy.tuningPower = original.tuningPower;
                    copy.tuningEconomy = original.tuningEconomy;
                    copy.tuningDesign = original.tuningDesign;
                    copy.tuningSafety = original.tuningSafety;

                    if (original.recipe != null)
                    {
                        copy.recipe = ScriptableObject.CreateInstance<CarRecipe>();
                        CopyRecipe(original.recipe, copy.recipe);
                    }
                    newCar.levels[i] = copy;
                }
            }
        }

        newCar.selectedTrimName = this.selectedTrimName;
        newCar.selectedTransmission = this.selectedTransmission;
        newCar.selectedOptionNames = new List<string>(this.selectedOptionNames);

        return newCar;
    }

    private void CopyRecipe(CarRecipe source, CarRecipe target)
    {
        target.engineRequired = source.engineRequired;
        target.bodyRequired = source.bodyRequired;
        target.wheelsRequired = source.wheelsRequired;
        target.electronicsRequired = source.electronicsRequired;
        target.assemblyCost = source.assemblyCost;
        target.enginePrice = source.enginePrice;
        target.bodyPrice = source.bodyPrice;
        target.wheelsPrice = source.wheelsPrice;
        target.electronicsPrice = source.electronicsPrice;
        target.batteryPrice = source.batteryPrice;

        if (source.seasonalCostMultipliers != null)
            target.seasonalCostMultipliers = (float[])source.seasonalCostMultipliers.Clone();
        else
        {
            target.seasonalCostMultipliers = new float[12];
            for (int i = 0; i < 12; i++) target.seasonalCostMultipliers[i] = 1f;
        }
    }

    public void ApplyRecipe(CarRecipe newRecipe)
    {
        if (newRecipe == null) return;
        if (recipe == null)
            recipe = ScriptableObject.CreateInstance<CarRecipe>();

        recipe.engineRequired = newRecipe.engineRequired;
        recipe.bodyRequired = newRecipe.bodyRequired;
        recipe.wheelsRequired = newRecipe.wheelsRequired;
        recipe.electronicsRequired = newRecipe.electronicsRequired;
        recipe.assemblyCost = newRecipe.assemblyCost;
        recipe.enginePrice = newRecipe.enginePrice;
        recipe.bodyPrice = newRecipe.bodyPrice;
        recipe.wheelsPrice = newRecipe.wheelsPrice;
        recipe.electronicsPrice = newRecipe.electronicsPrice;
        recipe.batteryPrice = newRecipe.batteryPrice;

        if (newRecipe.seasonalCostMultipliers != null)
            recipe.seasonalCostMultipliers = (float[])newRecipe.seasonalCostMultipliers.Clone();
    }

    public float GetTuningPriceModifier()
    {
        int total = currentPower + currentEconomy + currentDesign + currentSafety;
        return 1f + total * 0.03f;
    }

    public float GetTuningDemandModifier()
    {
        int total = currentPower + currentEconomy + currentDesign + currentSafety;
        float bonus = Mathf.Min(total * 0.0125f, 0.5f);
        return 1f + bonus;
    }

    public float GetDemandPriceModifier()
    {
        float demand = CurrentDemandMultiplier;
        return 0.8f + 0.4f * demand;
    }

    public int GetModifiedAssemblyCost()
    {
        CarRecipe currentRecipe = GetCurrentRecipe();
        if (currentRecipe == null) return 0;
        return currentRecipe.GetModifiedAssemblyCost();
    }

    /// <summary>
    /// Себестоимость с учётом уровня и скидки платформы.
    /// Делегирует расчёт в CarCostCalculator (единый источник правды).
    /// </summary>
    public int GetProductionCostWithLevel()
    {
        if (ServiceRegistry.TryResolve<CarCostCalculator>(out var calc))
            return Mathf.RoundToInt(calc.GetBaseCost(this) * (1f - calc.GetPlatformDiscount(this)));

        // Fallback, если сервис ещё не зарегистрирован
        float baseCost = (levels != null && currentLevel > 0 && currentLevel - 1 < levels.Length && levels[currentLevel - 1] != null)
            ? levels[currentLevel - 1].productionCost
            : productionCost;
        float discount = PlatformManager.Instance?.GetTotalProductionDiscount(this) ?? 0f;
        return Mathf.RoundToInt(baseCost * (1f + currentLevel * 0.1f) * (1f - discount));
    }

    public int GetModifiedPrice(float priceModifier)
    {
        int baseForPrice = (currentPrice != 0) ? currentPrice : basePrice;
        float tuningPrice = baseForPrice * GetTuningPriceModifier();
        float finalPrice = tuningPrice * priceModifier * GetDemandPriceModifier();

        // 🆕 Двигатель: бонус к цене
    if (engineDesign != null && engineDesign.isDeveloped)
        finalPrice *= 1f + engineDesign.GetPriceBonus();

        // Интерьер — наценка (стоимость опций × 1.5 — маржа 50%)
        if (interiorConfig != null)
        {
            float interiorCost = interiorConfig.GetTotalCost();
            finalPrice += interiorCost * 1.5f;
        }

        if (isElectric && CarCompanyManager.Instance?.EconomyManager?.IsEvSubsidyActive == true)
            finalPrice *= 1.15f;

        return Mathf.RoundToInt(finalPrice);
    }

    public float CalculateRating(float priceModifier)
    {
        float quality = (currentPower + currentEconomy + currentDesign + currentSafety) * 0.5f + currentLevel * 2f;
        float price = GetModifiedPrice(priceModifier);
        float priceFactor = (basePrice + 50f) / (price + 50f);
        float rating = quality * priceFactor * 0.8f;
        return Mathf.Clamp(rating, 1f, 10f);
    }

    public int GetModifiedProductionCost(float costModifier)
    {
        return Mathf.RoundToInt(productionCost * costModifier);
    }

    public void SyncCurrentToMax()
    {
        currentPower = tuningPower;
        currentEconomy = tuningEconomy;
        currentDesign = tuningDesign;
        currentSafety = tuningSafety;
    }

    public CarRecipe GetCurrentRecipe()
    {
        if (levels != null && currentLevel > 0 && currentLevel - 1 < levels.Length && levels[currentLevel - 1].recipe != null)
            return levels[currentLevel - 1].recipe;
        return recipe;
    }

    public float CurrentDemandMultiplier
    {
        get
        {
            float baseDemand = (levels != null && currentLevel > 0 && currentLevel - 1 < levels.Length)
                ? levels[currentLevel - 1].demandMultiplier
                : demandMultiplier;

            if (baseDemand < 0.1f || baseDemand > 10f)
            {
                Debug.LogWarning($"[CarBlueprint] {carName}: некорректный demandMultiplier = {baseDemand}, сбрасываем на 1.0");
                baseDemand = 1f;
                demandMultiplier = 1f;
                if (levels != null && currentLevel > 0 && currentLevel - 1 < levels.Length)
                    levels[currentLevel - 1].demandMultiplier = 1f;
            }

            return baseDemand * newsMultiplier;
        }
    }
}

[System.Serializable]
public class LevelData
{
    [Header("Визуал")]
    public GameObject prefab;

    [Header("Экономика")]
    public int levelPrice;
    public int productionCost;
    public float demandMultiplier = 1f;

    [Header("Рецепт")]
    public CarRecipe recipe;

    [Header("Тюнинг (макс.)")]
    public int tuningPower = 0;
    public int tuningEconomy = 0;
    public int tuningDesign = 0;
    public int tuningSafety = 0;
}

[System.Serializable]
public struct DemandRange
{
    public float min;
    public float max;
}