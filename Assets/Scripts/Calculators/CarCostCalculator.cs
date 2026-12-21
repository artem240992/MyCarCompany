using UnityEngine;
using System.Linq;

/// <summary>
/// Единый сервис расчёта себестоимости, цены и прибыли автомобиля.
/// Заменяет разрозненные расчёты в CarBlueprint, UIManager, EconomyManager.
/// </summary>
public class CarCostCalculator
{
    private readonly EconomyManager _economy;
    private PlatformManager _platforms;

    /// <summary>
    /// Конструктор только с EconomyManager.
    /// PlatformManager резолвится лениво через ServiceRegistry (или fallback на PlatformManager.Instance).
    /// </summary>
    public CarCostCalculator(EconomyManager economy)
    {
        _economy = economy;
    }

    /// <summary>Перегрузка для явной передачи PlatformManager (например, в тестах с моком).</summary>
    public CarCostCalculator(EconomyManager economy, PlatformManager platforms)
    {
        _economy = economy;
        _platforms = platforms;
    }

    // Ленивая резолюция PlatformManager — не падаем, если сервис ещё не зарегистрирован
    private PlatformManager Platforms
    {
        get
        {
            if (_platforms == null)
            {
                // Пытаемся через ServiceRegistry
                if (!ServiceRegistry.TryResolve(out _platforms))
                {
                    // Fallback — синглтон
                    _platforms = PlatformManager.Instance;
                }
            }
            return _platforms;
        }
    }

    public float GetPartCost(CarBlueprint car)
    {
        if (car == null || car.recipe == null) return 0f;

        var recipe = car.recipe;
        var partsMarket = CarCompanyManager.Instance?.PartsMarketManager;
        if (partsMarket == null) return 0f;

        float total = 0f;
        total += (recipe.enginePrice >= 0 ? recipe.enginePrice : partsMarket.GetPartPrice(PartType.Engine)) * recipe.engineRequired;
        total += (recipe.bodyPrice >= 0 ? recipe.bodyPrice : partsMarket.GetPartPrice(PartType.Body)) * recipe.bodyRequired;
        total += (recipe.wheelsPrice >= 0 ? recipe.wheelsPrice : partsMarket.GetPartPrice(PartType.Wheels)) * recipe.wheelsRequired;
        total += (recipe.electronicsPrice >= 0 ? recipe.electronicsPrice : partsMarket.GetPartPrice(PartType.Electronics)) * recipe.electronicsRequired;
        return total;
    }

    public float GetBaseCost(CarBlueprint car)
    {
        if (car == null) return 0f;

        float baseCost = (car.levels != null && car.currentLevel > 0 && car.currentLevel - 1 < car.levels.Length && car.levels[car.currentLevel - 1] != null)
            ? car.levels[car.currentLevel - 1].productionCost
            : car.productionCost;

        return baseCost * (1f + car.currentLevel * 0.1f);
    }

    public float GetPlatformDiscount(CarBlueprint car)
    {
        if (car == null || Platforms == null) return 0f;
        return Platforms.GetTotalProductionDiscount(car);
    }

    public float GetOptionsCost(CarBlueprint car, out float trimMultiplier)
    {
        trimMultiplier = 1f;
        if (car == null || car.recipe == null || car.recipe.availableTrims == null) return 0f;

        var trim = car.recipe.availableTrims.FirstOrDefault(t => t.trimName == car.selectedTrimName);
        if (trim == null) return 0f;

        trimMultiplier = trim.priceMultiplier;
        float optionsCost = 0f;
        if (trim.availableOptions != null)
        {
            foreach (var opt in trim.availableOptions)
            {
                if (car.selectedOptionNames.Contains(opt.optionName))
                    optionsCost += opt.additionalCost;
            }
        }
        return optionsCost;
    }

    public float GetProductionCost(CarBlueprint car, bool includeOptions = true)
    {
        if (car == null) return 0f;

        float baseCost = GetBaseCost(car) + GetPartCost(car);
        float optionsCost = 0f;
        float trimMult = 1f;

        if (includeOptions)
            optionsCost = GetOptionsCost(car, out trimMult);

        float costWithOptions = (baseCost + optionsCost) * trimMult;
        float discount = GetPlatformDiscount(car);
        return costWithOptions * (1f - discount);
    }

    public int GetModifiedPrice(CarBlueprint car)
    {
        if (car == null || _economy == null) return 0;

        int baseForPrice = (car.currentPrice != 0) ? car.currentPrice : car.basePrice;
        float tuningPrice = baseForPrice * car.GetTuningPriceModifier();
        float finalPrice = tuningPrice * _economy.TotalPriceModifier * car.GetDemandPriceModifier();

        if (car.isElectric && _economy.IsEvSubsidyActive)
            finalPrice *= 1.15f;

        return Mathf.RoundToInt(finalPrice);
    }

    public float GetProfit(CarBlueprint car)
    {
        if (car == null || _economy == null) return 0f;

        float cost = GetProductionCost(car);
        int price = GetModifiedPrice(car);
        float profitBeforeTax = price - cost;

        // GetTaxRate требует DifficultyManager — оборачиваем в try/catch
        float taxRate = 0f;
        try { taxRate = _economy.GetTaxRate(car); }
        catch { taxRate = 0.05f; /* fallback */ }

        return profitBeforeTax * (1f - taxRate);
    }

    public (float cost, int price, float profit) GetStats(CarBlueprint car)
    {
        return (GetProductionCost(car), GetModifiedPrice(car), GetProfit(car));
    }
}