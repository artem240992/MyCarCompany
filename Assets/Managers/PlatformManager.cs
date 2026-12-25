using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PlatformManager : MonoBehaviour
{
    public static PlatformManager Instance { get; private set; }

    [Header("Все платформы (заполнить в инспекторе)")]
    public Platform[] allPlatforms;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    // ============================================================
    // МЕТОДЫ ДЛЯ СОВМЕСТИМОСТИ СО СТАРОЙ СИСТЕМОЙ
    // (вызываются из ProductionManager, SaveLoadManager, UIManager)
    // ============================================================

    /// <summary>
    /// Регистрирует модель на платформе.
    /// Вызывается из ProductionManager при производстве.
    /// </summary>
    public void RegisterModelOnPlatform(Platform platform, CarBlueprint model)
    {
        if (platform == null || model == null) return;
        // Обновляем счётчик использованных моделей
        platform.usedModelsCount = GetModelCount(platform);
    }

    /// <summary>Перегрузка для вызова с одним аргументом (модель).</summary>
    public void RegisterModelOnPlatform(CarBlueprint model)
    {
        if (model == null) return;
        RegisterModelOnPlatform(model.platform, model);
    }

    /// <summary>Перегрузка для вызова с именем модели.</summary>
    public void RegisterModelOnPlatform(string modelName)
    {
        if (string.IsNullOrEmpty(modelName)) return;
        var tech = CarCompanyManager.Instance?.TechManager;
        if (tech?.AvailableCars == null) return;
        var car = tech.AvailableCars.FirstOrDefault(c => c != null && c.carName == modelName);
        if (car != null) RegisterModelOnPlatform(car.platform, car);
    }

    /// <summary>
    /// Сбрасывает состояние всех платформ (при новой игре).
    /// Вызывается из SaveLoadManager.
    /// </summary>
    public void ResetPlatforms()
    {
        if (allPlatforms == null) return;
        foreach (var p in allPlatforms)
        {
            if (p == null) continue;
            p.currentLevel = 0;
            p.usedModelsCount = 0;
        }
    }

    /// <summary>
    /// Возвращает список платформ в разработке.
    /// В новой системе разработка мгновенная — возвращаем пустой список.
    /// </summary>
    public List<Platform> GetDevelopingPlatforms()
    {
        return new List<Platform>();
    }

    /// <summary>
    /// Прогресс разработки платформы (0..1).
    /// В новой системе: 1 если разработана, иначе 0.
    /// </summary>
    public float GetDevelopmentProgress(Platform platform)
    {
        if (platform == null) return 0f;
        return platform.isDeveloped ? 1f : 0f;
    }

    public float GetDevelopmentProgress(string platformName)
    {
        return GetDevelopmentProgress(GetPlatformByName(platformName));
    }

    /// <summary>
    /// Проверяет, разблокирована ли технология платформы.
    /// </summary>
        /// <summary>Проверяет, изучена ли технология, открывающая платформу для разработки.</summary>
        /// 
    /// <summary>Строгая проверка технологии платформы. Отключается только в EditMode-тестах.</summary>
    public static bool StrictTechChecks = true;
    public bool IsPlatformTechUnlocked(Platform platform)
    {
        if (platform == null) return false;
        if (!StrictTechChecks) return true;

        var tech = CarCompanyManager.Instance?.TechManager;
        return tech != null && tech.IsPlatformUnlocked(platform);
    }


    public bool IsPlatformTechUnlocked(string platformName)
    {
        return IsPlatformTechUnlocked(GetPlatformByName(platformName));
    }

    // ============================================================
    // НОВАЯ СИСТЕМА: МОДЕЛЬНЫЙ РЯД И УРОВНИ ПЛАТФОРМ
    // ============================================================

    public Platform GetPlatformByName(string platformName)
    {
        if (string.IsNullOrEmpty(platformName) || allPlatforms == null) return null;
        return allPlatforms.FirstOrDefault(p => p != null && p.platformName == platformName);
    }

    /// <summary>
    /// Улучшает платформу на следующий уровень (инстант, платно).
    /// </summary>
    public bool TryDevelopPlatform(Platform platform)
    {
        if (InnovationDepartment.Instance?.IsInDevelopment(platform) == true)
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Платформа «{platform.platformName}» уже в разработке — используйте «Ускорить»");
            return false;
        }

                if (!IsPlatformTechUnlocked(platform))
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Платформа «{platform.platformName}» не открыта: изучите технологию «Разработка {platform.platformName}»");
            return false;
        }


        if (platform == null || platform.currentLevel >= platform.maxLevel) return false;

        int cost = platform.NextLevelCost;
        if (cost < 0) return false;

        var economy = CarCompanyManager.Instance?.EconomyManager;
        if (economy == null || !economy.SpendMoney(cost)) return false;

        platform.currentLevel++;
        // Апгрейд реально произошёл: жалобы на надёжность снимаем у всех машин платформы
        foreach (var c in GetModelsOnPlatform(platform))
            CarReviewManager.Instance?.ClearReliabilityComplaints(c.carName);

        CarCompanyManager.Instance?.UIManager?.ShowNotification(
            $"Платформа «{platform.platformName}» улучшена до уровня {platform.currentLevel}!");

        CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
        return true;
    }

    public float GetPlatformDiscount(CarBlueprint car)
    {
        if (car == null || car.platform == null) return 0f;
        return car.platform.CurrentDiscount;
    }

    public float GetModelLineupDiscount(Platform platform)
    {
        if (platform == null) return 0f;
        int count = GetModelsOnPlatform(platform).Count;
        return Mathf.Min(count * 0.05f, 0.20f);
    }

    public float GetTotalProductionDiscount(CarBlueprint car)
    {
        if (car == null || car.platform == null) return 0f;
        return Mathf.Clamp(
            GetPlatformDiscount(car) + GetModelLineupDiscount(car.platform),
            0f, 0.50f);
    }

    public List<CarBlueprint> GetModelsOnPlatform(Platform platform)
    {
        if (platform == null) return new List<CarBlueprint>();

        var tech = CarCompanyManager.Instance?.TechManager;
        if (tech == null || tech.AvailableCars == null) return new List<CarBlueprint>();

        return tech.AvailableCars
            .Where(c => c != null && c.platform == platform)
            .ToList();
    }

    public int GetModelCount(Platform platform) => GetModelsOnPlatform(platform).Count;

    /// <summary>
    /// Создаёт новый CarBlueprint на основе платформы и добавляет в TechManager.
    /// </summary>
    public CarBlueprint CreateModelOnPlatform(Platform platform, string modelName, CarType carType, int basePrice, int productionCost)
    {
        if (platform == null || string.IsNullOrEmpty(modelName))
        {
            Debug.LogWarning("[PlatformManager] CreateModelOnPlatform: некорректные параметры");
            return null;
        }

        if (!platform.isDeveloped)
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Платформа «{platform.platformName}» ещё не разработана!");
            return null;
        }

        var tech = CarCompanyManager.Instance?.TechManager;
        if (tech == null)
        {
            Debug.LogWarning("[PlatformManager] TechManager не найден");
            return null;
        }

        if (tech.AvailableCars != null && tech.AvailableCars.Any(c => c != null && c.carName == modelName))
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Модель «{modelName}» уже существует!");
            return null;
        }

        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = modelName;
        car.platform = platform;
        car.carType = carType;
        car.basePrice = basePrice;
        car.currentPrice = basePrice;
        car.productionCost = productionCost;
        car.demandMultiplier = 1f;
        car.newsMultiplier = 1f;
        car.currentLevel = 0;
        car.carIcon = null;
        car.carPrefab = null;

        car.recipe = ScriptableObject.CreateInstance<CarRecipe>();
        car.recipe.engineRequired = 1;
        car.recipe.bodyRequired = 1;
        car.recipe.wheelsRequired = 4;
        car.recipe.electronicsRequired = 1;
        car.recipe.assemblyCost = Mathf.Max(50, productionCost / 3);
        car.recipe.isElectric = carType != null && (carType.typeName?.ToLower().Contains("электр") ?? false);

        platform.usedModelsCount = GetModelCount(platform) + 1;

        tech.RegisterCustomCar(car);

        CarCompanyManager.Instance?.UIManager?.ShowNotification(
            $"Модель «{modelName}» создана на платформе «{platform.platformName}»!");

        CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
        return car;
    }


    public void FillSaveData(SaveData data)
{
    data.platformLevels = new List<PlatformSaveData>();
    foreach (var p in allPlatforms)                       // ← имя поля со списком платформ
    {
        if (p == null) continue;
        data.platformLevels.Add(new PlatformSaveData
        {
            platformName = p.platformName,
            currentLevel = p.currentLevel
        });
    }
}

public void LoadFromSave(SaveData data)
{
    if (data.platformLevels == null) return;
    foreach (var s in data.platformLevels)
    {
        var p = GetPlatformByName(s.platformName);
        if (p != null) p.currentLevel = s.currentLevel;
    }
}

}