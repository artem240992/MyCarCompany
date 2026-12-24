using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class DemandManager : MonoBehaviour
{
    public float DemandUpdateInterval = 5f;

    private EconomyManager economy => CarCompanyManager.Instance?.EconomyManager;
    private TechManager tech => CarCompanyManager.Instance?.TechManager;
    private CompetitorManager competitor => CarCompanyManager.Instance?.CompetitorManager;
    private UIManager ui => CarCompanyManager.Instance?.UIManager;

    // ---- Штрафы от конкурентов (временные) ----
    [System.NonSerialized]
    public Dictionary<string, float> demandPenalties = new Dictionary<string, float>();
    private Dictionary<string, Coroutine> penaltyCoroutines = new Dictionary<string, Coroutine>();

    // ---- Множитель от инвестиций ----
    private float temporaryBoost = 1f;

    // ---- Настройка бонуса за уровень ----
    [Header("Влияние улучшений на спрос")]
    [SerializeField] private float demandBonusPerLevel = 0.1f;

    private float interactiveNewsMultiplier = 1f;

    // ---- Последний рассчитанный спрос по каждой машине ----
    // Источник истины для истории: заполняется в UpdateDemand,
    // уже включает ВСЕ множители (сезонность, зимний, интерьер, новости и т.д.).
    private Dictionary<CarBlueprint, float> lastComputedDemand = new Dictionary<CarBlueprint, float>();

    public void Initialize()
    {
        // Чистим кэш при повторной инициализации (например, после NewGame)
        lastComputedDemand.Clear();
        demandPenalties.Clear();
        penaltyCoroutines.Clear();
        temporaryBoost = 1f;
        interactiveNewsMultiplier = 1f;
    }

    public void ApplyDemandPenalty(string carName, float penalty, float duration)
    {
        if (string.IsNullOrEmpty(carName)) return;
        if (penaltyCoroutines.ContainsKey(carName) && penaltyCoroutines[carName] != null)
            CarCompanyManager.Instance?.StopCoroutine(penaltyCoroutines[carName]);

        demandPenalties[carName] = penalty;
        var mgr = CarCompanyManager.Instance;
        if (mgr != null)
            penaltyCoroutines[carName] = mgr.StartCoroutine(ClearPenaltyAfter(carName, duration));
        UpdateDemand();
    }

    public void ApplyNewsDemandMultiplier(float multiplier)
    {
        interactiveNewsMultiplier = Mathf.Clamp(multiplier, 0.5f, 1.5f);
        UpdateDemand();
    }

    private IEnumerator ClearPenaltyAfter(string carName, float duration)
    {
        yield return new WaitForSeconds(duration);
        demandPenalties.Remove(carName);
        penaltyCoroutines.Remove(carName);
        UpdateDemand();
    }

    public void ResetPenalties()
    {
        var mgr = CarCompanyManager.Instance;
        foreach (var coroutine in penaltyCoroutines.Values)
            if (coroutine != null && mgr != null)
                mgr.StopCoroutine(coroutine);
        demandPenalties.Clear();
        penaltyCoroutines.Clear();
    }

    public void ApplyTemporaryBoost(float bonus)
    {
        temporaryBoost += bonus;
        temporaryBoost = Mathf.Clamp(temporaryBoost, 0.5f, 3f);
        UpdateDemand();
    }

    // ======================== ОСНОВНОЙ МЕТОД ОБНОВЛЕНИЯ СПРОСА ========================

    public void UpdateDemand()
    {
        if (economy == null || tech == null) return;

        UpdateNewsMultipliers();

        List<CarBlueprint> allCars = GetAllPossibleCars();
        if (allCars == null || allCars.Count == 0) return;

        float reputationModifier = Mathf.Clamp(1f + (economy.Reputation - 50) / 100f, 0.5f, 1.5f);
        float avgPrice = CalculateAverageMarketPrice(allCars);

        // 🛡 Защита от null DifficultyManager
        var difficultyManager = CarCompanyManager.Instance?.DifficultyManager;
        float difficultyModifier = difficultyManager != null
            ? difficultyManager.CurrentDemandModifier
            : 1f;

        // 🎄 Общая сезонность (sin-волна по месяцам)
        float seasonalModifier = economy.GetSeasonalDemandModifier();

        foreach (CarBlueprint car in allCars)
        {
            if (car == null) continue;

            // CurrentDemandMultiplier = baseDemand * newsMultiplier (без сезонности — см. CarBlueprint)
            float baseDemand = car.CurrentDemandMultiplier;
            float priceFactor = CalculatePriceFactor(car, avgPrice);

            float marketingBonus = 1f;
            float brandModifier = 1f;
            if (MarketingManager.Instance != null)
            {
                marketingBonus = MarketingManager.Instance.GetDemandModifierForCar(car.carName);
                brandModifier = MarketingManager.Instance.GetBrandModifier();
            }

            float competitorPressure = CalculateCompetitorPressure(car);

            float penalty = 1f;
            if (demandPenalties.TryGetValue(car.carName, out float p))
                penalty = p;

            float tuningModifier = car.GetTuningDemandModifier();
            float boost = temporaryBoost;
            float levelBonus = 1f + car.currentLevel * demandBonusPerLevel;

            // 🎄 Зимний модификатор по типу машины + бонус платформы
            float winterMultiplier = GetWinterSeasonalMultiplier(car);

            // 🚗 Интерьер: бонус к спросу от опций салона
            float interiorBonus = car.interiorConfig != null
                ? car.interiorConfig.GetDemandBonus()
                : 0f;
            float interiorMultiplier = 1f + interiorBonus;

            // 🆕 Двигатель: бонус к спросу
            float engineBonus = (car.engineDesign != null && car.engineDesign.isDeveloped)
                ? car.engineDesign.GetDemandBonus()
                : 0f;
            float engineMultiplier = 1f + engineBonus;

            float finalDemand = baseDemand
                * interactiveNewsMultiplier
                * GetElectricDemandModifier(car)
                * priceFactor
                * marketingBonus
                * brandModifier
                * (1f - competitorPressure)
                * penalty
                * tuningModifier
                * reputationModifier
                * boost
                * levelBonus
                * difficultyModifier
                * seasonalModifier
                * winterMultiplier
                * interiorMultiplier
                * engineMultiplier;

            finalDemand = Mathf.Clamp(finalDemand, 0.3f, 2.5f);

            if (car.currentLevel > 0 && car.levels != null && car.currentLevel - 1 < car.levels.Length)
            {
                car.levels[car.currentLevel - 1].demandMultiplier = finalDemand;
            }
            else
            {
                car.demandMultiplier = finalDemand;
            }

            lastComputedDemand[car] = finalDemand;
        }

        // Чистим словарь от машин, которых больше нет в списке доступных
        var validCars = new HashSet<CarBlueprint>(allCars);
        var staleKeys = lastComputedDemand.Keys.Where(k => k == null || !validCars.Contains(k)).ToList();
        foreach (var key in staleKeys)
            lastComputedDemand.Remove(key);

        ui?.UpdateCarCards();
        ui?.UpdateMoneyLabels();
    }

    private void UpdateNewsMultipliers()
    {
        var allCars = GetAllPossibleCars();
        if (allCars == null) return;

        bool newsActive = NewsManager.Instance != null && NewsManager.Instance.IsNewsActive;
        float importance = newsActive ? NewsManager.Instance.CurrentImportance : 0f;

        // 🛡 Защита от null DifficultyManager
        var difficultyManager = CarCompanyManager.Instance?.DifficultyManager;
        DifficultyManager.DifficultyLevel difficulty = difficultyManager != null
            ? difficultyManager.CurrentDifficulty
            : DifficultyManager.DifficultyLevel.Normal;
        int diffIndex = (int)difficulty;

        foreach (var car in allCars)
        {
            if (car == null) continue;
            if (newsActive)
            {
                float min = 0.8f;
                float max = 1.2f;
                if (car.newsDemandRanges != null && car.newsDemandRanges.Length > diffIndex)
                {
                    var range = car.newsDemandRanges[diffIndex];
                    min = range.min;
                    max = range.max;
                }
                car.newsMultiplier = Mathf.Lerp(min, max, importance);
            }
            else
            {
                car.newsMultiplier = 1f;
            }
        }
    }

    // ==========================================
    // 🎄 СЕЗОННЫЙ МОДИФИКАТОР ПО ТИПУ МАШИНЫ
    // ==========================================

    /// <summary>
    /// Возвращает множитель спроса от зимнего сезона для конкретного типа машины.
    /// Работает только в декабре–январе (месяцы 12, 1).
    /// Бонус платформы (WinterHandling и прогрессия) учитывается только
    /// для разработанных платформ — все обращения под защитой от null.
    /// </summary>
    public float GetWinterSeasonalMultiplier(CarBlueprint car)
    {
        if (car == null) return 1f;

        int month = GameTimeManager.Instance != null
            ? GameTimeManager.Instance.currentMonth
            : 1;

        bool isWinter = (month == 12 || month == 1);
        if (!isWinter) return 1f;

        float multiplier = 1f;

        string type = car.carType != null ? (car.carType.typeName?.ToLower() ?? "") : "";

        if (type.Contains("внедорож") || type.Contains("suv") || type.Contains("кроссов"))
            multiplier = 1.15f;
        else if (type.Contains("спорт") || type.Contains("sport") || type.Contains("купе"))
            multiplier = 0.90f;
        else if (type.Contains("груз") || type.Contains("truck"))
            multiplier = 1.10f;

        // ==== ПЛАТФОРМА: WinterHandling и прогрессия только под проверкой на null ====
        Platform platform = car.platform;
        if (platform != null && platform.isDeveloped)
        {
            if (platform.bonusType == PlatformBonusType.WinterHandling)
                multiplier *= 1f + Mathf.Clamp(platform.bonusValue, 0f, 0.5f);

            if (platform.CurrentWinterBonus > 0f)
                multiplier *= 1f + platform.CurrentWinterBonus;

            multiplier = Mathf.Clamp(multiplier, 0.8f, 1.6f);
        }

        return multiplier;
    }

    public float ApplyWinterDemandModifier(CarBlueprint car, float baseDemand)
    {
        return baseDemand * GetWinterSeasonalMultiplier(car);
    }

    // ======================== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ========================

    private float CalculateAverageMarketPrice(List<CarBlueprint> cars)
    {
        if (cars == null || cars.Count == 0) return 100f;

        // 🛡 Защита от null economy
        float priceMod = economy?.TotalPriceModifier ?? 1f;

        float sum = 0f;
        int count = 0;
        foreach (var car in cars)
        {
            if (car == null) continue;
            sum += car.GetModifiedPrice(priceMod);
            count++;
        }
        return count > 0 ? sum / count : 100f;
    }

    public float GetElectricDemandModifier(CarBlueprint car)
    {
        if (car == null || !car.isElectric) return 1f;

        float coverage = 0.5f;
        if (ChargingManager.Instance != null)
            coverage = ChargingManager.Instance.GetGlobalCoverage();

        return 0.7f + 0.3f * coverage;
    }

    private float CalculatePriceFactor(CarBlueprint car, float avgPrice)
    {
        if (car == null || avgPrice <= 0) return 1f;

        // 🛡 Защита от null economy
        float priceMod = economy?.TotalPriceModifier ?? 1f;

        float carPrice = car.GetModifiedPrice(priceMod);
        float ratio = carPrice / avgPrice;
        float factor = 1f / Mathf.Lerp(0.5f, 1.5f, ratio);
        return Mathf.Clamp(factor, 0.5f, 1.5f);
    }

    private float CalculateCompetitorPressure(CarBlueprint car)
    {
        if (car == null || competitor == null || competitor.Competitors == null) return 0f;

        float totalPressure = 0f;
        foreach (var comp in competitor.Competitors)
        {
            if (comp == null) continue;
            if (comp.availableCars != null && comp.availableCars.Contains(car))
            {
                totalPressure += comp.marketShare * 0.8f;
            }
        }
        return Mathf.Clamp(totalPressure, 0f, 0.8f);
    }

    private List<CarBlueprint> GetAllPossibleCars()
    {
        var all = new List<CarBlueprint>();
        if (tech != null && tech.AvailableCars != null)
            all.AddRange(tech.AvailableCars);
        if (tech != null && tech.Technologies != null)
        {
            foreach (var t in tech.Technologies)
                if (t != null && t.unlockedCar != null && !all.Contains(t.unlockedCar))
                    all.Add(t.unlockedCar);
        }
        return all;
    }

    public float GetDemandModifierForCar(string carName)
    {
        var all = GetAllPossibleCars();
        if (all == null) return 1f;
        var car = all.FirstOrDefault(c => c != null && c.carName == carName);
        return car != null ? car.CurrentDemandMultiplier : 1f;
    }

    public void RecordDemandHistory()
    {
        var allCars = GetAllPossibleCars();
        if (allCars == null || allCars.Count == 0) return;

        foreach (var car in allCars)
        {
            if (car == null) continue;

            // Берём спрос из последнего расчёта UpdateDemand.
            // Он уже включает ВСЕ множители: сезонность, зимний, интерьер,
            // новости, репутацию, тюнинг, платформу и т.д.
            // ❗ Повторно применять зимний множитель НЕ нужно — это давало
            // двойное умножение и «мусор» в истории.
            if (!lastComputedDemand.TryGetValue(car, out float currentDemand))
                continue; // спрос ещё не рассчитан — историю не пишем

            // 🛡 Защита от «мусорных» значений (цена вместо спроса и т.п.)
            if (currentDemand < 0.1f || currentDemand > 10f)
            {
                Debug.LogWarning($"[Demand] {car.carName}: некорректный спрос {currentDemand}, пропускаем");
                continue;
            }

            if (car.demandHistory == null) car.demandHistory = new List<float>();
            car.demandHistory.Add(currentDemand);
            if (car.demandHistory.Count > 12)
                car.demandHistory.RemoveAt(0);
        }
    }
}