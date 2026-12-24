using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Отдел инноваций: разрабатывает платформы и двигатели во времени.
/// Игрок может:
///  - Запустить медленную разработку (бесплатно, N месяцев)
///  - Ускорить уже идущий проект (доплатить → готово сразу)
///  - Или разработать мгновенно за полную цену (как раньше, через Engine/PlatformManager)
/// </summary>
public class InnovationDepartment : MonoBehaviour
{
    public static InnovationDepartment Instance { get; private set; }

    [Header("Настройки")]
    [Tooltip("Сколько проектов можно вести одновременно")]
    public int maxConcurrentProjects = 3;

    [Tooltip("Требовать учёных для бесплатной разработки (отключать только в тестах)")]
    public bool requireScientists = true;

    [Tooltip("За каждые N инженеров — минус 1 месяц к сроку")]
    public int engineersPerMonthDiscount = 3;

    private readonly List<InnovationProject> activeProjects = new List<InnovationProject>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.OnMonthChanged += OnMonthChanged;
    }

    private void OnDestroy()
    {
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.OnMonthChanged -= OnMonthChanged;
    }

    // ==================== СТАРТ МЕДЛЕННОЙ РАЗРАБОТКИ ====================

    /// <summary>Начинает разработку двигателя (медленно, бесплатно).</summary>
    public bool TryStartEngineProject(EngineDesign engine)
    {
        if (engine == null || engine.currentLevel >= engine.maxLevel) return false;
        if (IsInDevelopment(engine)) return false;
        if (activeProjects.Count >= maxConcurrentProjects)
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Отдел инноваций занят ({activeProjects.Count}/{maxConcurrentProjects} проектов)!");
            return false;
        }

        // 🆕 Нужны учёные (отключается флагом в EditMode-тестах)
        if (requireScientists)
        {
            var eco = CarCompanyManager.Instance?.EconomyManager;
            if (eco == null || eco.ScientistCount <= 0)
            {
                CarCompanyManager.Instance?.UIManager?.ShowNotification(
                    "🔬 Нужен хотя бы 1 учёный в отделе кадров для бесплатной разработки!");
                return false;
            }
        }

        int months = engine.GetMonthsForNextLevel();
        months = ApplyEngineerBonus(months);

        activeProjects.Add(new InnovationProject
        {
            type = InnovationProjectType.Engine,
            targetName = engine.engineName,
            targetLevel = engine.currentLevel + 1,
            monthsRemaining = months,
            totalMonths = months
        });

        CarCompanyManager.Instance?.UIManager?.ShowNotification(
            $"🔬 Начата разработка двигателя «{engine.engineName}» ({months} мес.)");
        return true;
    }

    /// <summary>Начинает разработку платформы (медленно, бесплатно).</summary>
    public bool TryStartPlatformProject(Platform platform)
    {
        if (platform == null || platform.currentLevel >= platform.maxLevel) return false;
        if (IsInDevelopment(platform)) return false;

        // Платформа должна быть открыта технологией «Разработка X»
        // (в EditMode-тестах проверка отключается флагом)
        if (PlatformManager.StrictTechChecks)
        {
            var pm = PlatformManager.Instance;
            if (pm == null || !pm.IsPlatformTechUnlocked(platform))
            {
                CarCompanyManager.Instance?.UIManager?.ShowNotification(
                    $"Сначала изучите технологию «Разработка {platform.platformName}»!");
                return false;
            }
        }


        if (activeProjects.Count >= maxConcurrentProjects)
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Отдел инноваций занят ({activeProjects.Count}/{maxConcurrentProjects} проектов)!");
            return false;
        }

        // 🆕 Нужны учёные (отключается флагом в EditMode-тестах)
        if (requireScientists)
        {
            var eco = CarCompanyManager.Instance?.EconomyManager;
            if (eco == null || eco.ScientistCount <= 0)
            {
                CarCompanyManager.Instance?.UIManager?.ShowNotification(
                    "🔬 Нужен хотя бы 1 учёный в отделе кадров для бесплатной разработки!");
                return false;
            }
        }

        int months = platform.GetMonthsForNextLevel();
        months = ApplyEngineerBonus(months);

        activeProjects.Add(new InnovationProject
        {
            type = InnovationProjectType.Platform,
            targetName = platform.platformName,
            targetLevel = platform.currentLevel + 1,
            monthsRemaining = months,
            totalMonths = months
        });

        CarCompanyManager.Instance?.UIManager?.ShowNotification(
            $"🔬 Начата разработка платформы «{platform.platformName}» ({months} мес.)");
        return true;
    }

    private int ApplyEngineerBonus(int baseMonths)
    {
        var eco = CarCompanyManager.Instance?.EconomyManager;
        if (eco == null) return baseMonths;

        int reduction = 0;
        reduction += eco.ScientistCount;              // 1 учёный = −1 месяц
        reduction += eco.EngineerCount / 3;           // 3 инженера = −1 месяц

        return Mathf.Max(1, baseMonths - reduction);
    }

    // ==================== УСКОРЕНИЕ ====================

    /// <summary>Ускоряет активный проект: платим полную стоимость — проект готов сразу.</summary>
    public bool TryAccelerateProject(InnovationProject project)
    {
        if (project == null || !activeProjects.Contains(project)) return false;

        // Обход через ускорение закрыт: платформа должна быть открыта технологией.
        // Проверка ДО оплаты — иначе при отказе деньги снимаются зря.
        if (project.type == InnovationProjectType.Platform)
        {
            var platformToCheck = PlatformManager.Instance?.GetPlatformByName(project.targetName);
            if (platformToCheck != null && !PlatformManager.Instance.IsPlatformTechUnlocked(platformToCheck))
            {
                CarCompanyManager.Instance?.UIManager?.ShowNotification(
                    $"Для ускорения разработки «{platformToCheck.platformName}» нужна технология «Разработка {platformToCheck.platformName}»");
                return false;
            }
        }

        var eco = CarCompanyManager.Instance?.EconomyManager;
        if (eco == null) return false;

        int cost = GetAccelerationCost(project);
        if (cost < 0) return false;
        if (!eco.SpendMoney(cost)) return false;

        CompleteProject(project);
        activeProjects.Remove(project);

        CarCompanyManager.Instance?.UIManager?.ShowNotification(
            $"⚡ Разработка ускорена! Оплачено ${cost}");
        return true;
    }

    /// <summary>Сколько стоит ускорить проект сейчас.</summary>
    public int GetAccelerationCost(InnovationProject project)
    {
        if (project == null) return -1;

        if (project.type == InnovationProjectType.Engine)
        {
            var engine = EngineManager.Instance?.GetEngineByName(project.targetName);
            return engine != null ? engine.NextLevelCost : -1;
        }
        else if (project.type == InnovationProjectType.Platform)
        {
            var platform = PlatformManager.Instance?.GetPlatformByName(project.targetName);
            return platform != null ? platform.NextLevelCost : -1;
        }
        return -1;
    }

    // ==================== ОТМЕНА ====================

    public bool CancelProject(InnovationProject project)
    {
        if (project == null || !activeProjects.Contains(project)) return false;
        activeProjects.Remove(project);
        CarCompanyManager.Instance?.UIManager?.ShowNotification(
            $"❌ Проект «{project.targetName}» отменён");
        return true;
    }

    // ==================== ПРОВЕРКИ ====================

    public bool IsInDevelopment(EngineDesign engine)
    {
        if (engine == null) return false;
        return activeProjects.Any(p =>
            p.type == InnovationProjectType.Engine && p.targetName == engine.engineName);
    }

    public bool IsInDevelopment(Platform platform)
    {
        if (platform == null) return false;
        return activeProjects.Any(p =>
            p.type == InnovationProjectType.Platform && p.targetName == platform.platformName);
    }

    public InnovationProject GetProjectForEngine(EngineDesign engine)
    {
        if (engine == null) return null;
        return activeProjects.FirstOrDefault(p =>
            p.type == InnovationProjectType.Engine && p.targetName == engine.engineName);
    }

    public InnovationProject GetProjectForPlatform(Platform platform)
    {
        if (platform == null) return null;
        return activeProjects.FirstOrDefault(p =>
            p.type == InnovationProjectType.Platform && p.targetName == platform.platformName);
    }

    public List<InnovationProject> GetActiveProjects() => new List<InnovationProject>(activeProjects);

    public int GetSlotsUsed() => activeProjects.Count;
    public int GetSlotsFree() => Mathf.Max(0, maxConcurrentProjects - activeProjects.Count);

    // ==================== МЕСЯЦ ПРОШЁЛ ====================

    private void OnMonthChanged()
    {
        if (activeProjects.Count == 0) return;

        for (int i = activeProjects.Count - 1; i >= 0; i--)
        {
            var proj = activeProjects[i];
            proj.monthsRemaining--;

            if (proj.monthsRemaining <= 0)
            {
                CompleteProject(proj);
                activeProjects.RemoveAt(i);
            }
        }

        // Обновляем UI, если окно инноваций открыто
        CarCompanyManager.Instance?.UIManager?.RefreshInnovationUI();
    }

    private void CompleteProject(InnovationProject proj)
    {
        if (proj.type == InnovationProjectType.Engine)
        {
            var engine = EngineManager.Instance?.GetEngineByName(proj.targetName);
            if (engine != null)
            {
                engine.currentLevel = Mathf.Min(engine.currentLevel + 1, engine.maxLevel);
                CarCompanyManager.Instance?.UIManager?.ShowNotification($"✅ Двигатель «{engine.engineName}» готов (ур. {engine.currentLevel})!");
                CarCompanyManager.Instance?.UIManager?.RefreshInnovationUI();
            }
        }
        else if (proj.type == InnovationProjectType.Platform)
        {
            var platform = PlatformManager.Instance?.GetPlatformByName(proj.targetName);
            if (platform != null)
            {
                // Страховка: без технологии платформа не завершается.
                // Проект «зависает» на 1 месяце до изучения технологии.
                                if (PlatformManager.StrictTechChecks)
                {
                    var pm = PlatformManager.Instance;
                    if (pm == null || !pm.IsPlatformTechUnlocked(platform))
                    {
                        proj.monthsRemaining = 1;
                        CarCompanyManager.Instance?.UIManager?.ShowNotification(
                            $"⏸ Разработка «{platform.platformName}» приостановлена: нужна технология «Разработка {platform.platformName}»");
                        return;
                    }
                }


                platform.currentLevel = Mathf.Min(platform.currentLevel + 1, platform.maxLevel);
                CarCompanyManager.Instance?.UIManager?.ShowNotification(
                    $"✅ Платформа «{platform.platformName}» готова (ур. {platform.currentLevel})!");
            }
        }

        CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
    }

    // ==================== СБРОС / СОХРАНЕНИЕ ====================

    public void ResetDepartment()
    {
        activeProjects.Clear();
    }

    public void FillSaveData(SaveData data)
    {
        if (data == null) return;
        data.innovationProjects = activeProjects.Select(p => new InnovationProjectSaveData
        {
            type = (int)p.type,
            targetName = p.targetName,
            targetLevel = p.targetLevel,
            monthsRemaining = p.monthsRemaining,
            totalMonths = p.totalMonths
        }).ToList();
    }

    public void LoadFromSave(SaveData data)
    {
        activeProjects.Clear();
        if (data?.innovationProjects == null) return;

        foreach (var d in data.innovationProjects)
        {
            activeProjects.Add(new InnovationProject
            {
                type = (InnovationProjectType)d.type,
                targetName = d.targetName,
                targetLevel = d.targetLevel,
                monthsRemaining = d.monthsRemaining,
                totalMonths = d.totalMonths
            });
        }
    }
}
