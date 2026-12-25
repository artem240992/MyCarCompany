using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;

public class SaveLoadManager : MonoBehaviour
{
    private const int MAX_SLOTS = 3;
    private int currentSlot = 0;
    private SaveData currentSaveData;

    private Coroutine autoSaveCoroutine;
    [SerializeField] private float autoSaveInterval = 30f;

    // public — чтобы тесты могли использовать тот же путь, не дублируя формат
    public string GetSavePath(int slot) => Application.persistentDataPath + $"/save_{slot}.json";

    public SaveData GetCurrentSaveData() => currentSaveData;

    public bool HasSaveFile(int slot = -1)
    {
        if (DemoManager.IsDemoBuild)
            return false; // в демо всегда говорим, что нет сохранений
        if (slot < 0) slot = currentSlot;
        return File.Exists(GetSavePath(slot));
    }

    public void SaveGame(int slot = -1)
    {
        if (DemoManager.IsDemoBuild)
        {
            UIManager.Instance?.ShowNotification("Сохранение недоступно в демо-версии.");
            return;
        }

        if (slot < 0) slot = currentSlot;

        // Проверка — ДО side-effect'а currentSlot = slot,
        // чтобы при отложенном сохранении состояние не менялось
        if (CarCompanyManager.Instance == null)
        {
            Debug.LogWarning("CarCompanyManager ещё не инициализирован, сохранение отложено");
            return;
        }

        currentSlot = slot;

        SaveData data = new SaveData();

        // ---- Менеджеры (FillSaveData = записать в data) ----
        InternationalManager.Instance?.FillSaveData(data);
        IPManager.Instance?.FillSaveData(data);
        PlatformManager.Instance?.FillSaveData(data);

        CarCompanyManager.Instance.EconomyManager.FillSaveData(data);
        CarCompanyManager.Instance.TechManager.FillSaveData(data);
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.FillSaveData(data);
        CarCompanyManager.Instance.ActionLogManager.FillSaveData(data);
        CarCompanyManager.Instance.AchievementManager.FillSaveData(data);
        CarCompanyManager.Instance.WarehouseManager.FillSaveData(data);
        if (ContractManager.Instance != null)
            ContractManager.Instance.FillSaveData(data);
        CarCompanyManager.Instance.PartsMarketManager.FillSaveData(data);
        MarketingManager.Instance?.FillSaveData(data);
        CarCompanyManager.Instance.CompetitorManager.FillSaveData(data);
        CarCompanyManager.Instance.CustomerManager.FillSaveData(data);

        LoanManager.Instance?.FillSaveData(data);
        InvestmentManager.Instance?.FillSaveData(data);
        InnovationDepartment.Instance?.FillSaveData(data);
        EngineManager.Instance?.FillSaveData(data);

        // 🆕 ОТЗЫВЫ: отзывы, ответы компании, goodwill, пресса, жалобы
        if (CarReviewManager.Instance != null)
            data.reviewsState = CarReviewManager.Instance.CaptureState();

        var ui = CarCompanyManager.Instance.UIManager;
        if (ui != null)
            data.difficulty = (int)ui.GetCurrentDifficulty();

        data.tutorialProgress = TutorialManager.Instance?.CurrentStep ?? -1;

        // ---- Бренд (ДО записи в файл!) ----
        if (BrandManager.Instance != null)
        {
            data.companyName = BrandManager.Instance.companyName;
        }

        // ---- Запись ----
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetSavePath(slot), json);
        currentSaveData = data;
        Debug.Log($"Игра сохранена в слот {slot} ({GetSavePath(slot)})");
    }

    public void LoadGame(int slot = -1)
    {
        if (DemoManager.IsDemoBuild)
        {
            // Заслон «новой игры»: первый же вызов загрузки после меню
            // перехватывает флаг и вместо загрузки делает сброс.
            if (PlayerPrefs.GetInt(MainMenuController.NewGameFlag, 0) == 1)
            {
                PlayerPrefs.SetInt(MainMenuController.NewGameFlag, 0);
                PlayerPrefs.Save();
                Debug.Log("[SaveLoad] Флаг новой игры: заменяю загрузку сбросом состояния");
                NewGame();
                return;
            }

            UIManager.Instance?.ShowNotification("Загрузка недоступна в демо-версии.");
            return;
        }

        if (slot < 0) slot = currentSlot;
        currentSlot = slot;

        string path = GetSavePath(slot);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"Файл сохранения слота {slot} не найден");
            return;
        }

        string json = File.ReadAllText(path);
        SaveData data = JsonUtility.FromJson<SaveData>(json);
        if (data == null)
        {
            Debug.LogError("Ошибка десериализации сохранения");
            return;
        }

        currentSaveData = data;

        // ---- ПОРЯДОК ВАЖЕН: базовые менеджеры → двигатели → платформы → машины ----
        // Двигатели загружаются ДО машин: LoadCreatedCars привязывает engineDesign
        // по имени через EngineManager.GetEngineByName — на момент вызова
        // созданные игроком двигатели должны уже существовать.
        InternationalManager.Instance?.LoadFromSave(data);
        IPManager.Instance?.LoadFromSave(data);
        CarCompanyManager.Instance?.CompetitorManager?.LoadFromSave(data);
        CarCompanyManager.Instance?.EconomyManager?.LoadFromSave(data);
        EngineManager.Instance?.LoadFromSave(data);          // 🆕 раньше TechManager
        CarCompanyManager.Instance?.TechManager?.LoadFromSave(data);
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.LoadFromSave(data.currentMonth, data.currentYear);
        CarCompanyManager.Instance?.ActionLogManager?.LoadFromSave(data);
        CarCompanyManager.Instance?.AchievementManager?.LoadFromSave(data);
        CarCompanyManager.Instance?.WarehouseManager?.LoadFromSave(data);
        if (ContractManager.Instance != null)
            ContractManager.Instance.LoadFromSave(data);
        CarCompanyManager.Instance?.PartsMarketManager?.LoadFromSave(data);
        CarCompanyManager.Instance?.CustomerManager?.LoadFromSave(data);
        MarketingManager.Instance?.LoadFromSave(data);
        PlatformManager.Instance?.LoadFromSave(data);

        // ---- ЗАГРУЗКА НОВЫХ ДАННЫХ ----
        // Инновации — после PlatformManager и EngineManager: завершение проектов
        // ищет цели по имени через GetPlatformByName / GetEngineByName.
        LoanManager.Instance?.LoadFromSave(data);
        InvestmentManager.Instance?.LoadFromSave(data);
        InnovationDepartment.Instance?.LoadFromSave(data);

        // 🆕 ОТЗЫВЫ: восстанавливаем до первого обновления UI-карточек.
        // Отзывы привязаны к имени машины (строке), поэтому порядок с машинами
        // не критичен — важна только проверка на null для старых сейвов.
        if (CarReviewManager.Instance != null && data.reviewsState != null)
            CarReviewManager.Instance.RestoreState(data.reviewsState);

        var ui = CarCompanyManager.Instance?.UIManager;
        if (ui != null)
        {
            if (data.difficulty >= 0 && data.difficulty <= 2)
                ui.SetDifficulty((UIManager.Difficulty)data.difficulty);

            ui.UpdateMoneyLabels();
            ui.UpdateReputationLabel();
            ui.UpdateDateTimeDisplay();
            ui.UpdateSavedDifficultyLabel();
            ui.UpdateUpgradeUI();
            ui.UpdateWarehouseLabels();
        }

        if (BrandManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(data.companyName))
                BrandManager.Instance.SetCompanyName(data.companyName);
        }

        Debug.Log($"Игра загружена из слота {slot}");
    }


    public void NewGame()
    {
        int slot = currentSlot;
        if (File.Exists(GetSavePath(slot)))
            File.Delete(GetSavePath(slot));

        currentSaveData = new SaveData();

        // 2. Сброс контрактов
        if (ContractManager.Instance != null)
        {
            ContractManager.Instance.ResetContracts();
        }

        // 3. Сброс конкурентов
        if (CarCompanyManager.Instance?.CompetitorManager != null)
        {
            CarCompanyManager.Instance.CompetitorManager.Initialize();
        }

        // 1. Сброс экономики и персонала
        CarCompanyManager.Instance?.EconomyManager?.ResetState();
        CarCompanyManager.Instance?.TechManager?.ResetTechs();
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.LoadFromSave(1, 2025);
        CarCompanyManager.Instance?.ActionLogManager?.ClearLogs();
        CarCompanyManager.Instance?.AchievementManager?.ResetProgress();
        CarCompanyManager.Instance?.WarehouseManager?.LoadFromSave(new SaveData());
        MarketingManager.Instance?.LoadFromSave(new SaveData());
        LoanManager.Instance?.LoadFromSave(new SaveData());
        InvestmentManager.Instance?.LoadFromSave(new SaveData());
        InnovationDepartment.Instance?.ResetDepartment();   // 🆕
        EngineManager.Instance?.ResetEngines();

        // 🆕 ОТЗЫВЫ: чистим отзывы, goodwill, прессу и жалобы —
        // иначе старые рейтинги перетекут в новую партию
        CarReviewManager.Instance?.ResetState();

        TutorialManager.Instance?.ResetProgress();

        // Сброс платформ
        if (PlatformManager.Instance != null)
            PlatformManager.Instance.ResetPlatforms();

        var ui = CarCompanyManager.Instance?.UIManager;
        if (ui != null)
        {
            ui.ShowWelcomeScreen();
            ui.UpdateMoneyLabels();
            ui.UpdateDateTimeDisplay();
        }

        Debug.Log("Новая игра начата в слоте " + slot);
    }

    public void StartAutoSave()
    {
        StopAutoSave();
        if (autoSaveCoroutine == null)
            autoSaveCoroutine = StartCoroutine(AutoSaveLoop());
    }

    public void StopAutoSave()
    {
        if (autoSaveCoroutine != null)
        {
            StopCoroutine(autoSaveCoroutine);
            autoSaveCoroutine = null;
        }
    }

    private IEnumerator AutoSaveLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(autoSaveInterval);
            SaveGame();
            Debug.Log("Автосохранение выполнено");
        }
    }

    private void OnDestroy()
    {
        StopAutoSave();
    }

    public void SaveSlot1() => SaveGame(0);
    public void SaveSlot2() => SaveGame(1);
    public void SaveSlot3() => SaveGame(2);
    public void LoadSlot1() => LoadGame(0);
    public void LoadSlot2() => LoadGame(1);
    public void LoadSlot3() => LoadGame(2);

    public void SaveGame() => SaveGame(currentSlot);
    public void LoadGame() => LoadGame(currentSlot);

    public void Initialize()
    {
        Debug.Log("SaveLoadManager инициализирован");
    }
}
