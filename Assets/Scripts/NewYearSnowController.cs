using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Рисует падающие снежинки поверх UI, когда включена новогодняя тема.
/// Вешается на тот же GameObject, что и UIDocument/UIManager.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class NewYearSnowController : MonoBehaviour
{
    [SerializeField] private int snowflakeCount = 25;
    [SerializeField] private float fallSpeed = 40f; // px/сек

    private UIDocument _doc;
    private VisualElement _root;
    private VisualElement _snowLayer;
    private readonly List<(Label label, float x, float y, float speed)> _snowflakes = new();
    private bool _scheduled;

    private void Awake()
    {
        _doc = GetComponent<UIDocument>();
    }

    private void Start()
    {
        if (_doc == null) return;
        _root = _doc.rootVisualElement;
        if (_root == null) return;

        // Защита от дублирования слоя
        if (_root.Q<VisualElement>("SnowLayer") != null) return;

        CreateSnowLayer();
        _root.schedule.Execute(UpdateVisibility).Every(200);
    }

    private void CreateSnowLayer()
    {
        _snowLayer = new VisualElement { name = "SnowLayer" };
        _snowLayer.pickingMode = PickingMode.Ignore;
        _snowLayer.style.position = Position.Absolute;
        _snowLayer.style.left = 0;
        _snowLayer.style.top = 0;
        _snowLayer.style.right = 0;
        _snowLayer.style.bottom = 0;
        _snowLayer.style.display = DisplayStyle.None;
        _root.Add(_snowLayer);

        for (int i = 0; i < snowflakeCount; i++)
        {
            var lbl = new Label("❄");
            lbl.pickingMode = PickingMode.Ignore;
            lbl.style.position = Position.Absolute;
            lbl.style.color = new Color(0.9f, 0.95f, 1f, 0.85f);
            lbl.style.fontSize = Random.Range(12, 28);
            lbl.style.unityFontStyleAndWeight = FontStyle.Bold;

            float x = Random.Range(0f, 1f);
            float y = Random.Range(-1f, 1f);
            float speed = Random.Range(0.5f, 1.5f);

            lbl.style.left = Length.Percent(x * 100f);
            lbl.style.top = Length.Percent(0f);

            _snowflakes.Add((lbl, x, y, speed));
            _snowLayer.Add(lbl);
        }

        _snowLayer.schedule.Execute(AnimateSnow).Every(33);
    }

    private void UpdateVisibility()
    {
        if (_snowLayer == null) return;
        bool enabled = ThemeManager.IsNewYearEnabled;
        _snowLayer.style.display = enabled ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void AnimateSnow()
    {
        if (!ThemeManager.IsNewYearEnabled) return;
        if (_snowLayer == null || _root == null) return;

        float contentHeight = _root.contentRect.height;
        if (contentHeight < 10f) return; // окно ещё не отрисовано

        float dt = 0.033f;

        for (int i = 0; i < _snowflakes.Count; i++)
        {
            var (lbl, x, y, speed) = _snowflakes[i];
            y += (fallSpeed * speed * dt) / contentHeight;

            if (y > 1.05f)
            {
                y = -0.05f;
                x = Random.Range(0f, 1f);
                lbl.style.fontSize = Random.Range(12, 28);
            }

            lbl.style.left = Length.Percent(x * 100f);
            lbl.style.top = Length.Percent(y * 100f);

            _snowflakes[i] = (lbl, x, y, speed);
        }
    }
}