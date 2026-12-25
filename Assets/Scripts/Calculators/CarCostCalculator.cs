using UnityEngine;
using System.Linq;

public class CarCostCalculator
{
    // Маржа над себестоимостью для автоцены (когда игрок не назначил цену).
    // Отдельная константа: basePriceMultiplier в EconomyManager занят инфляцией
    // и уже входит в TotalPriceModifier — дублировать его здесь нельзя.
    private const float DefaultMargin = 1.2f;

    private readonly EconomyManager _economy;
    private PlatformManager _platforms;

    public CarCostCalculator(EconomyManager economy)
    {
        _economy = economy;
    }

    public CarCostCalculator(EconomyManager economy, PlatformManager platforms)
    {
        _economy = economy;
        _platforms = platforms;
    }

    private PlatformManager Platforms
    {
        get
        {
            if (_platforms == null)
            {
                if (!ServiceRegistry.TryResolve(out _platforms))
                    _platforms = PlatformManager.Instance;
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
            foreach (var opt in trim.availableOptions)
                if (car.selectedOptionNames.Contains(opt.optionName))
                    optionsCost += opt.additionalCost;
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
        float interiorCost = car.interiorConfig?.GetTotalCost() ?? 0f;

        // Двигатель: стоимость производства
        float engineCost = (car.engineDesign != null && car.engineDesign.isDeveloped)
            ? car.engineDesign.GetProductionCost()
            : 0f;

        // Интерьер не участвует в скидке платформы — это отдельная статья
        return costWithOptions * (1f - discount) + interiorCost + engineCost;
    }

    public int GetModifiedPrice(CarBlueprint car)
    {
        if (car == null || _economy == null) return 0;
        return ComputePrice(car, null);
    }

    /// <summary>Цена с учётом конкретной комплектации (для партий склада).</summary>
    public int GetModifiedPrice(CarBlueprint car, string trimName)
    {
        if (car == null || _economy == null) return 0;
        return ComputePrice(car, trimName);
    }

    private int ComputePrice(CarBlueprint car, string trimNameOverride)
    {
        float trimMult = 1f;
        if (trimNameOverride != null)
        {
            var trim = car.recipe != null && car.recipe.availableTrims != null
                ? car.recipe.availableTrims.FirstOrDefault(t => t != null && t.trimName == trimNameOverride)
                : null;
            trimMult = trim != null ? trim.priceMultiplier : 1f;
        }
        else
        {
            GetOptionsCost(car, out trimMult);
        }

        // База — цена, назначенная игроком в конфигураторе; 0 = не задана,
        // берём basePrice с маржей. currentPrice НИКТО не перезаписывает
        // вычисленным значением — иначе вернётся петля.
        int baseForPrice;
        if (car.currentPrice != 0)
        {
            baseForPrice = car.currentPrice; // цену задал игрок — не трогаем
        }
        else
        {
            // Автоцена: себестоимость с маржей
            baseForPrice = Mathf.RoundToInt(car.basePrice * DefaultMargin);
        }

        float finalPrice = baseForPrice * car.GetTuningPriceModifier() * trimMult * _economy.TotalPriceModifier;

        if (car.interiorConfig != null)
            finalPrice += car.interiorConfig.GetTotalCost() * 1.5f;

        // Двигатель: бонус к цене
        if (car.engineDesign != null && car.engineDesign.isDeveloped)
            finalPrice *= 1f + car.engineDesign.GetPriceBonus();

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
        float taxRate = 0f;
        try { taxRate = _economy.GetTaxRate(car); } catch { taxRate = 0.05f; }
        return profitBeforeTax * (1f - taxRate);
    }

    public (float cost, int price, float profit) GetStats(CarBlueprint car)
    {
        return (GetProductionCost(car), GetModifiedPrice(car), GetProfit(car));
    }
}
