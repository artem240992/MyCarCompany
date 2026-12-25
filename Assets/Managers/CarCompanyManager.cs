using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

public class CarCompanyManager : MonoBehaviour
{
    public static CarCompanyManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private UIDocument uiDoc;

    [Header("Бренд")]
    public int logoIndex; // индекс эмблемы, выбранной игроком

    [Header("Стартовые машины")]
    [SerializeField] private CarBlueprint[] startCars;

    [Header("Визуализация производства")]
    [SerializeField] private GameObject carDisplayPrefab;
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [Header("Имена технологий (для ссылок)")]
    [SerializeField] private string bulkProductionTechName = "Массовое производство";
    [SerializeField] private string carUpgradeTechName = "Улучшить авто";

    [Header("Дополнительные технологии (ассеты)")]
    [SerializeField] private TechnologyAsset[] additionalTechnologies;

    public EngineManager EngineManager { get; private set; }
    public InnovationDepartment InnovationDepartment { get; private set; }

    public CustomerManager CustomerManager { get; private set; }

    // ---- Существующие менеджеры ----
    public UIManager UIManager { get; private set; }
    public EconomyManager EconomyManager { get; private set; }
    public ProductionManager ProductionManager { get; private set; }
    public TechManager TechManager { get; private set; }
    public CompetitorManager CompetitorManager { get; private set; }
    public DemandManager DemandManager { get; private set; }
    public SaveLoadManager SaveLoadManager { get; private set; }
    public DifficultyManager DifficultyManager { get; private set; }
    public ActionLogManager ActionLogManager { get; private set; }
    public AchievementManager AchievementManager { get; private set; }

    public ChargingManager ChargingManager { get; private set; }

    // ---- Менеджеры запчастей и маркетинга ----
    public WarehouseManager WarehouseManager { get; private set; }
    public PartsMarketManager PartsMarketManager { get; private set; }
    public PartsProductionManager PartsProductionManager { get; private set; }
    public MarketingManager MarketingManager { get; private set; }

    // ===== НОВЫЕ МЕНЕДЖЕРЫ =====
    public LoanManager LoanManager { get; private set; }
    public InvestmentManager InvestmentManager { get; private set; }

    public InternationalManager InternationalManager { get; private set; }
    public IPManager IPManager { get; private set; }
    public ContractManager ContractManager { get; private set; }

    public CarBlueprint[] StartCars => startCars;
    public string BulkProductionTechName => bulkProductionTechName;
    public string CarUpgradeTechName => carUpgradeTechName;
    public TechnologyAsset[] AdditionalTechnologies => additionalTechnologies;

    private void Awake()
    {
        if (InnovationDepartment.Instance == null)
        {
            var idGo = new GameObject("InnovationDepartment");
            idGo.AddComponent<InnovationDepartment>();
        }

        if (PlatformManager.Instance == null)
        {
            var pmGo = new GameObject("PlatformManager");
            pmGo.AddComponent<PlatformManager>();
        }

        if (EngineManager.Instance == null)   // 🆕
        {
            var emGo = new GameObject("EngineManager");
            emGo.AddComponent<EngineManager>();
        }

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 🆕 Защита индекса эмблемы: значение из инспектора или сейва всегда валидно
        if (logoIndex < 0) logoIndex = 0;

        if (GameTimeManager.Instance == null)
            gameObject.AddComponent<GameTimeManager>();

        if (TutorialManager.Instance == null)
            gameObject.AddComponent<TutorialManager>();

        // ---- Инициализация менеджеров ----
        UIManager = GetComponent<UIManager>() ?? gameObject.AddComponent<UIManager>();
        EconomyManager = GetComponent<EconomyManager>() ?? gameObject.AddComponent<EconomyManager>();
        ProductionManager = GetComponent<ProductionManager>() ?? gameObject.AddComponent<ProductionManager>();
        TechManager = GetComponent<TechManager>() ?? gameObject.AddComponent<TechManager>();
        CompetitorManager = GetComponent<CompetitorManager>() ?? gameObject.AddComponent<CompetitorManager>();
        CustomerManager = GetComponent<CustomerManager>() ?? gameObject.AddComponent<CustomerManager>();
        ChargingManager = GetComponent<ChargingManager>() ?? gameObject.AddComponent<ChargingManager>();
        DemandManager = GetComponent<DemandManager>() ?? gameObject.AddComponent<DemandManager>();
        SaveLoadManager = GetComponent<SaveLoadManager>() ?? gameObject.AddComponent<SaveLoadManager>();
        DifficultyManager = GetComponent<DifficultyManager>() ?? gameObject.AddComponent<DifficultyManager>();
        ActionLogManager = GetComponent<ActionLogManager>() ?? gameObject.AddComponent<ActionLogManager>();
        AchievementManager = GetComponent<AchievementManager>() ?? gameObject.AddComponent<AchievementManager>();

        // ---- Менеджеры запчастей и маркетинга ----
        WarehouseManager = GetComponent<WarehouseManager>() ?? gameObject.AddComponent<WarehouseManager>();
        PartsMarketManager = GetComponent<PartsMarketManager>() ?? gameObject.AddComponent<PartsMarketManager>();
        PartsProductionManager = GetComponent<PartsProductionManager>() ?? gameObject.AddComponent<PartsProductionManager>();
        MarketingManager = GetComponent<MarketingManager>() ?? gameObject.AddComponent<MarketingManager>();

        // ===== НОВЫЕ МЕНЕДЖЕРЫ =====
        LoanManager = GetComponent<LoanManager>() ?? gameObject.AddComponent<LoanManager>();
        InvestmentManager = GetComponent<InvestmentManager>() ?? gameObject.AddComponent<InvestmentManager>();

        InternationalManager = GetComponent<InternationalManager>() ?? gameObject.AddComponent<InternationalManager>();
        IPManager = GetComponent<IPManager>() ?? gameObject.AddComponent<IPManager>();
        ContractManager = GetComponent<ContractManager>() ?? gameObject.AddComponent<ContractManager>();

        #if DEMO_BUILD
        if (DemoManager.Instance == null)
            gameObject.AddComponent<DemoManager>();
        #endif

        // 🆕 Регистрация сервисов — ДО Start(), чтобы TechManager.Initialize() видел их
        RegisterServices();
    }

    /// <summary>
    /// Регистрирует все менеджеры в ServiceRegistry.
    /// Вызывается в конце Awake — до того, как Start() запустит TechManager.Initialize().
    /// </summary>
    private void RegisterServices()
    {
        ServiceRegistry.Clear();

        // Менеджеры-поля (не синглтоны)
        if (EconomyManager != null)          ServiceRegistry.Register(EconomyManager);
        if (TechManager != null)             ServiceRegistry.Register(TechManager);
        if (DemandManager != null)           ServiceRegistry.Register(DemandManager);
        if (CompetitorManager != null)       ServiceRegistry.Register(CompetitorManager);
        if (ProductionManager != null)       ServiceRegistry.Register(ProductionManager);
        if (UIManager != null)               ServiceRegistry.Register(UIManager);
        if (SaveLoadManager != null)         ServiceRegistry.Register(SaveLoadManager);
        if (DifficultyManager != null)       ServiceRegistry.Register(DifficultyManager);
        if (ActionLogManager != null)        ServiceRegistry.Register(ActionLogManager);
        if (AchievementManager != null)      ServiceRegistry.Register(AchievementManager);
        if (CustomerManager != null)         ServiceRegistry.Register(CustomerManager);
        if (ChargingManager != null)         ServiceRegistry.Register(ChargingManager);
        if (WarehouseManager != null)        ServiceRegistry.Register(WarehouseManager);
        if (PartsMarketManager != null)      ServiceRegistry.Register(PartsMarketManager);
        if (PartsProductionManager != null)  ServiceRegistry.Register(PartsProductionManager);
        if (MarketingManager != null)        ServiceRegistry.Register(MarketingManager);
        if (LoanManager != null)             ServiceRegistry.Register(LoanManager);
        if (InvestmentManager != null)       ServiceRegistry.Register(InvestmentManager);
        if (InternationalManager != null)    ServiceRegistry.Register(InternationalManager);
        if (IPManager != null)               ServiceRegistry.Register(IPManager);
        if (ContractManager != null)         ServiceRegistry.Register(ContractManager);
        if (InnovationDepartment.Instance != null) ServiceRegistry.Register(InnovationDepartment.Instance);

        // Синглтоны
        if (PlatformManager.Instance != null) ServiceRegistry.Register(PlatformManager.Instance);

        // 🆕 Калькулятор себестоимости — после того как EconomyManager уже зарегистрирован
        if (EconomyManager != null)
            ServiceRegistry.Register(new CarCostCalculator(EconomyManager));

        if (EngineManager.Instance != null) ServiceRegistry.Register(EngineManager.Instance);
        if (InnovationDepartment.Instance != null) ServiceRegistry.Register(InnovationDepartment.Instance);

        ServiceRegistry.Register(new CarReviewManager());

        Debug.Log("[CarCompanyManager] Сервисы зарегистрированы в ServiceRegistry");
        
    }

    private void Start()
{
    if (PlatformManager.Instance == null)
    {
        var pmGo = new GameObject("PlatformManager");
        pmGo.AddComponent<PlatformManager>();
    }

    UIManager.Initialize(uiDoc);

    float startMoney = 1000f;
    float profitMultiplier = 1f;
    EconomyManager.Initialize(startMoney, profitMultiplier);

    ProductionManager.Initialize(carDisplayPrefab, startPoint, endPoint);
    TechManager.Initialize(startCars);
    CompetitorManager.Initialize();
    DemandManager.Initialize();
    SaveLoadManager.Initialize();
    DifficultyManager.Initialize();

    AchievementManager.Initialize();

    EconomyManager.OnMoneyChanged += UIManager.UpdateMoneyLabels;
    EconomyManager.OnMoneyChanged += ProductionManager.UpdateButtons;

    // 🆕 Восстановление выбранной эмблемы между сессиями
    logoIndex = PlayerPrefs.GetInt("logoIndex", logoIndex);

    // После записи истории:
    CarCompanyManager.Instance.DemandManager.RecordDemandHistory();

    // Если окно графика открыто, обновить его
    if (UIManager.Instance != null && UIManager.Instance.IsDemandGraphOpen())
    {
        UIManager.Instance.DrawDemandGraph();
    }

    if (TutorialManager.Instance == null)
        Debug.LogError("TutorialManager не создан!");

    // ---------- Решение: новая игра или продолжение ----------
    bool newGameRequested = PlayerPrefs.GetInt(MainMenuController.NewGameFlag, 0) == 1;
    bool loadRequested = PlayerPrefs.GetInt(MainMenuController.LoadSaveFlag, 0) == 1;

    if (newGameRequested)
    {
        PlayerPrefs.SetInt(MainMenuController.NewGameFlag, 0);
        PlayerPrefs.Save();
        Debug.Log("[Main] Запрошена новая игра — полный сброс состояния");
        SaveLoadManager.NewGame();
    }
    else if (SaveLoadManager.HasSaveFile())
    {
        SaveLoadManager.LoadGame();
        UIManager.CloseWelcomeScreen();
    }
    else
    {
        if (PlayerPrefs.HasKey("TutorialCompleted"))
            PlayerPrefs.DeleteKey("TutorialCompleted");
        UIManager.ShowWelcomeScreen();
    }

    StartCoroutine(EconomyManager.PassiveIncomeLoop());
    CompetitorManager.StartCompetitorAI();
    DifficultyManager.StartEconomicEventsIfHard();

    ContractManager.Instance.OnContractCompleted += (contract) =>
    {
        EconomyManager.RewardContract(contract);
        UIManager.Instance?.ShowNotification($"✅ Контракт выполнен: {contract.title}! Награда: ${contract.rewardMoney:F0}");
    };

    ContractManager.Instance.OnContractFailed += (contract) =>
    {
        EconomyManager.PenalizeContract(contract);
        UIManager.Instance?.ShowNotification($"❌ Контракт провален: {contract.title}. Штраф: ${contract.penaltyMoney:F0}");
    };
}


    // ============================================================
    // ==== ПЛАТФОРМЫ: регистрация новой модели (единая точка входа) ====
    // ============================================================
    public void RegisterNewModel(CarBlueprint newModel)
    {
        if (newModel == null) return;

        // Регистрируем на платформе (экономия масштаба считает по этому списку)
        if (newModel.platform != null && !newModel.platform.registeredModels.Contains(newModel))
        {
            newModel.platform.registeredModels.Add(newModel);
            newModel.platform.usedModelsCount = newModel.platform.registeredModels.Count;
        }

        // Добавляем в список доступных машин игрока
        TechManager.RegisterCustomCar(newModel);

        // Пересчитываем спрос, чтобы модель сразу имела актуальный множитель
        DemandManager?.UpdateDemand();
        UIManager?.UpdateCarCards();

        Debug.Log($"[Platform] Зарегистрирована новая модель: {newModel.carName} " +
                  $"на платформе {(newModel.platform != null ? newModel.platform.platformName : "—")} " +
                  $"(моделей на платформе: {newModel.platform?.RegisteredModelsCount ?? 0})");
    }

    private void Update()
    {
        if (DifficultySelector.Blocking) return;   // панель сложности открыта — игра стоит
        if (Input.GetKeyDown(KeyCode.Escape))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private void OnApplicationQuit()
    {
        SaveLoadManager?.SaveGame();
    }
}
