using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Базовый класс для контроллеров окон UI Toolkit.
/// Наследники работают только со своей частью дерева и своими сервисами.
/// </summary>
public abstract class WindowController
{
    protected VisualElement Root { get; private set; }
    protected UIManager UI { get; private set; }
    protected EconomyManager Economy => ServiceRegistry.Resolve<EconomyManager>();
    protected TechManager Tech => ServiceRegistry.Resolve<TechManager>();
    protected DemandManager Demand => ServiceRegistry.Resolve<DemandManager>();
    protected PlatformManager Platforms => ServiceRegistry.Resolve<PlatformManager>();
    protected CarCostCalculator Calculator => ServiceRegistry.Resolve<CarCostCalculator>();
    protected bool IsDarkTheme => UI != null && UI.IsDarkThemeInternal;

    /// <summary>Вызывается UIManager при инициализации. Не переопределять — используйте OnBind.</summary>
    public void Bind(VisualElement root, UIManager uiManager)
    {
        Root = root;
        UI = uiManager;
        OnBind();
    }

    /// <summary>Инициализация: найти элементы, подписать кнопки, загрузить состояние.</summary>
    protected abstract void OnBind();

    /// <summary>Обновить UI (перечитать данные, перерисовать список).</summary>
    public virtual void Refresh() { }

    /// <summary>Окно стало видимым.</summary>
    public virtual void OnShow() { }

    /// <summary>Окно скрыто.</summary>
    public virtual void OnHide() { }

    /// <summary>Хелпер для поиска элемента по имени.</summary>
    protected T Q<T>(string name) where T : VisualElement => Root?.Q<T>(name);

    /// <summary>Хелпер для подписки кнопки.</summary>
    protected void Subscribe(string buttonName, System.Action action)
    {
        var btn = Q<Button>(buttonName);
        if (btn != null) btn.clicked += () => action?.Invoke();
        else Debug.LogWarning($"[{GetType().Name}] Кнопка '{buttonName}' не найдена");
    }
}