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

    private string GetSavePath(int slot) => Application.persistentDataPath + $"/save_{slot}.json";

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
        currentSlot = slot;

        if (CarCompanyManager.Instance == null)
        {
            Debug.LogWarning("CarCompanyManager ещё не инициализирован, сохранение отложено");
            return;
        }

        SaveData data = new SaveData();

        // ---- Менеджеры (FillSaveData = записать в data) ----
        InternationalManager.Instance?.FillSaveData(data);   // ✅ было LoadFromSave
        IPManager.Instance?.FillSaveData(data);              // ✅ было LoadFromSave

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

        var ui = CarCompanyManager.Instance.UIManager;
        if (ui != null)
            data.difficulty = (int)ui.GetCurrentDifficulty();

        data.tutorialProgress = TutorialManager.Instance?.CurrentStep ?? -1;

        // ---- Бренд (ДО записи в файл!) ----
        if (BrandManager.Instance != null)
        {
            data.companyName = BrandManager.Instance.companyName;
            // если логотип хранится как путь:
            // data.companyLogoPath = BrandManager.Instance.LogoPath;
        }

        // ---- Запись ----
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetSavePath(slot), json);
        currentSaveData = data;
        Debug.Log($"Игра сохранена в слот {slot} ({GetSavePath(slot)})");
    }   // ← вот этой закрывающей скобки не хватало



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

        InternationalManager.Instance?.LoadFromSave(data);
        IPManager.Instance?.LoadFromSave(data);
        CarCompanyManager.Instance.CompetitorManager.LoadFromSave(data);
        CarCompanyManager.Instance.EconomyManager.LoadFromSave(data);
        CarCompanyManager.Instance.TechManager.LoadFromSave(data);
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.LoadFromSave(data.currentMonth, data.currentYear);
        CarCompanyManager.Instance.ActionLogManager.LoadFromSave(data);
        CarCompanyManager.Instance.AchievementManager.LoadFromSave(data);
        CarCompanyManager.Instance.WarehouseManager.LoadFromSave(data);
        if (ContractManager.Instance != null)
            ContractManager.Instance.LoadFromSave(data);
        CarCompanyManager.Instance.PartsMarketManager.LoadFromSave(data);
        CarCompanyManager.Instance.CustomerManager.LoadFromSave(data);
        MarketingManager.Instance?.LoadFromSave(data);

        // ---- ЗАГРУЗКА НОВЫХ ДАННЫХ ----
        LoanManager.Instance?.LoadFromSave(data);
        InvestmentManager.Instance?.LoadFromSave(data);

        var ui = CarCompanyManager.Instance.UIManager;
        if (ui != null && data.difficulty >= 0 && data.difficulty <= 2)
            ui.SetDifficulty((UIManager.Difficulty)data.difficulty);

        ui.UpdateMoneyLabels();
        ui.UpdateReputationLabel();
        ui.UpdateDateTimeDisplay();
        ui.UpdateSavedDifficultyLabel();
        ui.UpdateUpgradeUI();
        ui.UpdateWarehouseLabels();

        if (BrandManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(data.companyName))
                BrandManager.Instance.SetCompanyName(data.companyName);
            // if (!string.IsNullOrEmpty(data.companyLogoPath))
            //     BrandManager.Instance.LoadLogoFromFile(data.companyLogoPath);
        }

        Debug.Log($"Игра загружена из слота {slot}");


    }

    public void NewGame()
    {
        int slot = currentSlot;
        if (File.Exists(GetSavePath(slot)))
            File.Delete(GetSavePath(slot));

        currentSaveData = new SaveData();

        
        // 2. ДОБАВЬТЕ СБРОС КОНТРАКТОВ:
        if (ContractManager.Instance != null)
        {
            ContractManager.Instance.ResetContracts();
        }

        // 3. ДОБАВЬТЕ СБРОС КОНКУРЕНТОВ:
        if (CarCompanyManager.Instance.CompetitorManager != null)
        {
            // Если нужно полностью пересоздать конкурентов (новые имена, машины):
            CarCompanyManager.Instance.CompetitorManager.Initialize(); 
            
            // ИЛИ, если вы хотите просто сбросить их деньги/репутацию:
            // CarCompanyManager.Instance.CompetitorManager.ResetCompetitors();
        }
        // 1. Сброс экономики и персонала (вы уже добавили это ранее)
        CarCompanyManager.Instance.EconomyManager.ResetState();
        CarCompanyManager.Instance.TechManager.ResetTechs();
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.LoadFromSave(1, 2025);
        CarCompanyManager.Instance.ActionLogManager.ClearLogs();
        CarCompanyManager.Instance.AchievementManager.ResetProgress();
        CarCompanyManager.Instance.WarehouseManager.LoadFromSave(new SaveData());
        MarketingManager.Instance?.LoadFromSave(new SaveData());
        LoanManager.Instance?.LoadFromSave(new SaveData());
        InvestmentManager.Instance?.LoadFromSave(new SaveData());

        TutorialManager.Instance?.ResetProgress();
        // Сброс платформ
        if (PlatformManager.Instance != null)
            PlatformManager.Instance.ResetPlatforms();

        var ui = CarCompanyManager.Instance.UIManager;
        ui.ShowWelcomeScreen();
        ui.UpdateMoneyLabels();
        ui.UpdateDateTimeDisplay();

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