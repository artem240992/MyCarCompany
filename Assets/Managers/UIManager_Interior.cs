using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

// Частичное дополнение UIManager: экран работы с интерьером автомобиля.
// Интерьеры рисуются кодом (UI Toolkit), переключение вариантов перекрашивает салон.
// Требуется, чтобы объявление класса в UIManager.cs было: public partial class UIManager : MonoBehaviour
public partial class UIManager : MonoBehaviour
{
    // ==================== ИНТЕРЬЕР САЛОНА ====================

    private class InteriorVariant
    {
        public string name;
        public string desc;
        public float costAdd;     // надбавка к себестоимости
        public float priceAdd;    // надбавка к цене продажи
        public Color cabin;       // общий фон салона
        public Color dash;        // приборная панель
        public Color dashAccent;  // акцентная полоса панели
        public Color seats;       // сиденья
        public Color seatAccent;  // строчка сидений
        public Color wheel;       // руль
        public Color console;     // центральная консоль
        public Color screen;      // дисплей мультимедиа
    }

    private static readonly InteriorVariant[] InteriorVariants = new InteriorVariant[]
    {
        new InteriorVariant
        {
            name = "Ткань «Стандарт»", desc = "Базовый серый тканевый салон. Без доплат.",
            costAdd = 0f, priceAdd = 0f,
            cabin = new Color(0.16f, 0.16f, 0.18f), dash = new Color(0.24f, 0.24f, 0.26f),
            dashAccent = new Color(0.38f, 0.38f, 0.41f), seats = new Color(0.30f, 0.30f, 0.33f),
            seatAccent = new Color(0.44f, 0.44f, 0.47f), wheel = new Color(0.20f, 0.20f, 0.22f),
            console = new Color(0.22f, 0.22f, 0.24f), screen = new Color(0.10f, 0.40f, 0.55f)
        },
        new InteriorVariant
        {
            name = "Кожа «Комфорт»", desc = "Тёмно-коричневая кожа с бежевыми вставками.",
            costAdd = 400f, priceAdd = 900f,
            cabin = new Color(0.16f, 0.11f, 0.08f), dash = new Color(0.30f, 0.20f, 0.13f),
            dashAccent = new Color(0.82f, 0.68f, 0.45f), seats = new Color(0.36f, 0.23f, 0.14f),
            seatAccent = new Color(0.82f, 0.68f, 0.45f), wheel = new Color(0.22f, 0.14f, 0.09f),
            console = new Color(0.24f, 0.16f, 0.10f), screen = new Color(0.10f, 0.45f, 0.60f)
        },
        new InteriorVariant
        {
            name = "Спорт «Алькантара»", desc = "Графитовая алькантара с красной строчкой.",
            costAdd = 700f, priceAdd = 1400f,
            cabin = new Color(0.09f, 0.09f, 0.10f), dash = new Color(0.13f, 0.13f, 0.15f),
            dashAccent = new Color(0.85f, 0.15f, 0.15f), seats = new Color(0.12f, 0.12f, 0.14f),
            seatAccent = new Color(0.85f, 0.15f, 0.15f), wheel = new Color(0.08f, 0.08f, 0.09f),
            console = new Color(0.11f, 0.11f, 0.12f), screen = new Color(0.75f, 0.20f, 0.15f)
        },
        new InteriorVariant
        {
            name = "Премиум «Люкс»", desc = "Кремовая кожа, деревянные вставки, золото.",
            costAdd = 1200f, priceAdd = 2800f,
            cabin = new Color(0.14f, 0.12f, 0.10f), dash = new Color(0.32f, 0.26f, 0.18f),
            dashAccent = new Color(0.85f, 0.70f, 0.35f), seats = new Color(0.85f, 0.80f, 0.68f),
            seatAccent = new Color(0.60f, 0.50f, 0.30f), wheel = new Color(0.18f, 0.13f, 0.09f),
            console = new Color(0.35f, 0.24f, 0.12f), screen = new Color(0.15f, 0.50f, 0.65f)
        },
        new InteriorVariant
        {
            name = "Электро «Минимализм»", desc = "Светлый салон с бирюзовыми акцентами.",
            costAdd = 900f, priceAdd = 1800f,
            cabin = new Color(0.20f, 0.21f, 0.23f), dash = new Color(0.85f, 0.86f, 0.88f),
            dashAccent = new Color(0.10f, 0.70f, 0.65f), seats = new Color(0.75f, 0.76f, 0.78f),
            seatAccent = new Color(0.45f, 0.55f, 0.55f), wheel = new Color(0.25f, 0.26f, 0.28f),
            console = new Color(0.60f, 0.61f, 0.63f), screen = new Color(0.10f, 0.65f, 0.60f)
        }
    };

    private const string InteriorOptionPrefix = "Интерьер: ";

    private VisualElement interiorOverlay;
    private ScrollView interiorContent;
    private VisualElement interiorScene;
    private Label interiorInfoLabel;
    private Button interiorApplyButton;
    private CarBlueprint currentInteriorCar;
    private int currentInteriorIndex = 0;
    private readonly List<Button> interiorVariantButtons = new List<Button>();

    // ---------- Открытие экрана ----------
    public void ShowInterior(CarBlueprint car)
    {
        currentInteriorCar = car;
        if (interiorOverlay == null)
        {
            interiorOverlay = BuildOverlayBase("Салон автомобиля", out interiorContent);
            if (interiorOverlay == null) return;
            BuildInteriorControls();
        }

        if (car == null)
        {
            interiorContent.Clear();
            interiorContent.Add(new Label("Сначала выберите машину в конфигураторе."));
            interiorOverlay.style.display = DisplayStyle.Flex;
            return;
        }

        // Если на машине уже стоит интерьер — показать его, иначе первый вариант
        InteriorVariant applied = GetAppliedInterior(car);
        int startIdx = 0;
        if (applied != null)
        {
            for (int i = 0; i < InteriorVariants.Length; i++)
                if (InteriorVariants[i].name == applied.name) { startIdx = i; break; }
        }
        SelectInterior(startIdx);

        interiorOverlay.style.display = DisplayStyle.Flex;
    }

    // ---------- Построение контролов ----------
    private void BuildInteriorControls()
    {
        interiorContent.Clear();
        interiorVariantButtons.Clear();

        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.flexWrap = Wrap.Wrap;
        row.style.justifyContent = Justify.Center;
        interiorContent.Add(row);

        for (int i = 0; i < InteriorVariants.Length; i++)
        {
            int idx = i;
            var b = new Button(() => SelectInterior(idx)) { text = InteriorVariants[i].name };
            b.style.marginLeft = 4;
            b.style.marginRight = 4;
            b.style.marginBottom = 4;
            b.style.borderTopWidth = 2;
            b.style.borderBottomWidth = 2;
            b.style.borderLeftWidth = 2;
            b.style.borderRightWidth = 2;
            row.Add(b);
            interiorVariantButtons.Add(b);
        }

        interiorScene = new VisualElement();
        interiorScene.style.alignSelf = Align.Center;
        interiorScene.style.marginTop = 10;
        interiorContent.Add(interiorScene);

        interiorInfoLabel = new Label();
        interiorInfoLabel.style.whiteSpace = WhiteSpace.Normal;
        interiorInfoLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
        interiorInfoLabel.style.alignSelf = Align.Center;
        interiorInfoLabel.style.marginTop = 8;
        interiorContent.Add(interiorInfoLabel);

        interiorApplyButton = new Button(ApplyInteriorVariant) { text = "Установить интерьер" };
        interiorApplyButton.style.alignSelf = Align.Center;
        interiorApplyButton.style.marginTop = 6;
        interiorContent.Add(interiorApplyButton);
    }

    private void SelectInterior(int idx)
    {
        currentInteriorIndex = Mathf.Clamp(idx, 0, InteriorVariants.Length - 1);
        for (int i = 0; i < interiorVariantButtons.Count && i < InteriorVariants.Length; i++)
        {
            bool sel = i == currentInteriorIndex;
            var b = interiorVariantButtons[i];
            Color bc = sel ? InteriorVariants[i].dashAccent : new Color(0.30f, 0.30f, 0.30f);
            b.style.borderTopColor = bc;
            b.style.borderBottomColor = bc;
            b.style.borderLeftColor = bc;
            b.style.borderRightColor = bc;
            b.style.unityFontStyleAndWeight = sel ? FontStyle.Bold : FontStyle.Normal;
        }
        RefreshInterior();
    }

    private void RefreshInterior()
    {
        if (interiorScene == null || interiorInfoLabel == null) return;
        var v = InteriorVariants[currentInteriorIndex];
        BuildInteriorScene(v);

        bool isDefault = v.costAdd <= 0f && v.priceAdd <= 0f;
        interiorInfoLabel.text = v.name + "\n" + v.desc + "\n" +
            (isDefault
                ? "Базовая комплектация"
                : string.Format("Себестоимость: +${0:N0}   Цена продажи: +${1:N0}", v.costAdd, v.priceAdd));
    }

    // ---------- Применение варианта к машине ----------
    private InteriorVariant GetAppliedInterior(CarBlueprint car)
    {
        if (car == null || car.selectedOptionNames == null) return null;
        string opt = car.selectedOptionNames.FirstOrDefault(o => o != null && o.StartsWith(InteriorOptionPrefix));
        if (opt == null) return null;
        return InteriorVariants.FirstOrDefault(v => opt == InteriorOptionPrefix + v.name);
    }

    private void ApplyInteriorVariant()
    {
        var car = currentInteriorCar;
        if (car == null) return;

        var v = InteriorVariants[currentInteriorIndex];
        var prev = GetAppliedInterior(car);

        float deltaPrice = v.priceAdd - (prev != null ? prev.priceAdd : 0f);
        float deltaCost = v.costAdd - (prev != null ? prev.costAdd : 0f);

        if (car.selectedOptionNames == null) car.selectedOptionNames = new List<string>();
        car.selectedOptionNames.RemoveAll(o => o != null && o.StartsWith(InteriorOptionPrefix));
        car.selectedOptionNames.Add(InteriorOptionPrefix + v.name);

        car.currentPrice = Mathf.Max(0, Mathf.RoundToInt(car.currentPrice + deltaPrice));
        car.productionCost = Mathf.Max(0, Mathf.RoundToInt(car.productionCost + deltaCost));

        string signPrice = deltaPrice >= 0 ? "+" : "";
        string signCost = deltaCost >= 0 ? "+" : "";
        ShowNotification(string.Format("Интерьер «{0}» установлен ({1}${2:N0} к цене)", v.name, signPrice, Mathf.Abs(deltaPrice)));

        var company = CarCompanyManager.Instance;
        if (company != null && company.TechManager != null)
            CreateCarCards(company.TechManager.AvailableCars);
    }

    // ==================== РИСОВАНИЕ САЛОНА ====================

    private static VisualElement MakeRect(Color color, float w, float h, float radius = 0f)
    {
        var e = new VisualElement();
        e.style.backgroundColor = color;
        e.style.width = w;
        e.style.height = h;
        if (radius > 0f)
        {
            e.style.borderTopLeftRadius = radius;
            e.style.borderTopRightRadius = radius;
            e.style.borderBottomLeftRadius = radius;
            e.style.borderBottomRightRadius = radius;
        }
        return e;
    }

    private static void SetRadius(VisualElement e, float r)
    {
        e.style.borderTopLeftRadius = r;
        e.style.borderTopRightRadius = r;
        e.style.borderBottomLeftRadius = r;
        e.style.borderBottomRightRadius = r;
    }

    private static void SetPosition(VisualElement e, float top, float left, float width, float height)
    {
        e.style.position = Position.Absolute;
        e.style.top = top;
        e.style.left = left;
        e.style.width = width;
        e.style.height = height;
    }

    private void BuildInteriorScene(InteriorVariant v)
    {
        interiorScene.Clear();

        // Салон целиком
        var root = MakeRect(v.cabin, 640, 400, 14);
        root.style.overflow = Overflow.Hidden;
        interiorScene.Add(root);

        Color doorColor = new Color(v.cabin.r * 0.65f, v.cabin.g * 0.65f, v.cabin.b * 0.65f);

        // Двери слева и справа
        var doorL = MakeRect(doorColor, 22, 330, 0);
        SetPosition(doorL, 60, 0, 22, 340);
        root.Add(doorL);
        var doorR = MakeRect(doorColor, 22, 330, 0);
        SetPosition(doorR, 60, 618, 22, 340);
        root.Add(doorR);

        // Ветровое стекло с «горизонтом»
        var glass = new VisualElement();
        SetPosition(glass, 16, 30, 580, 88);
        glass.style.backgroundColor = new Color(0.45f, 0.62f, 0.75f, 0.92f);
        glass.style.borderTopLeftRadius = 34;
        glass.style.borderTopRightRadius = 34;
        root.Add(glass);
        var horizon = new VisualElement();
        SetPosition(horizon, 54, 0, 580, 34);
        horizon.style.backgroundColor = new Color(0.55f, 0.68f, 0.52f);
        glass.Add(horizon);
        var sun = MakeRect(new Color(1f, 0.95f, 0.7f, 0.9f), 40, 40, 20);
        SetPosition(sun, 10, 60, 40, 40);
        glass.Add(sun);

        // Приборная панель
        var dash = new VisualElement();
        SetPosition(dash, 96, 0, 640, 100);
        dash.style.backgroundColor = v.dash;
        dash.style.borderTopLeftRadius = 26;
        dash.style.borderTopRightRadius = 26;
        root.Add(dash);

        // Акцентная полоса на панели
        var strip = MakeRect(v.dashAccent, 560, 5, 2);
        SetPosition(strip, 2, 40, 560, 5);
        dash.Add(strip);

        // Дисплей мультимедиа
        var screenOuter = MakeRect(new Color(0.05f, 0.05f, 0.06f), 170, 62, 8);
        SetPosition(screenOuter, 16, 232, 170, 62);
        dash.Add(screenOuter);
        var screenInner = MakeRect(v.screen, 154, 46, 5);
        SetPosition(screenInner, 8, 8, 154, 46);
        screenOuter.Add(screenInner);
        var screenText = new Label("AUDIO / NAV");
        screenText.style.position = Position.Absolute;
        screenText.style.top = 12;
        screenText.style.left = 0;
        screenText.style.right = 0;
        screenText.style.unityTextAlign = TextAnchor.MiddleCenter;
        screenText.style.fontSize = 12;
        screenText.style.color = Color.white;
        screenInner.Add(screenText);

        // Дефлекторы
        var ventL = MakeRect(new Color(0.08f, 0.08f, 0.09f), 70, 16, 4);
        SetPosition(ventL, 22, 110, 70, 16);
        dash.Add(ventL);
        var ventR = MakeRect(new Color(0.08f, 0.08f, 0.09f), 70, 16, 4);
        SetPosition(ventR, 22, 460, 70, 16);
        dash.Add(ventR);

        // Приборный щиток за рулём
        var cluster = MakeRect(new Color(0.06f, 0.06f, 0.07f), 110, 46, 6);
        SetPosition(cluster, 44, 92, 110, 46);
        dash.Add(cluster);
        var gauge = MakeRect(v.dashAccent, 60, 6, 3);
        SetPosition(gauge, 20, 25, 60, 6);
        cluster.Add(gauge);

        // Руль
        var wheelOuter = new VisualElement();
        SetPosition(wheelOuter, 168, 88, 122, 122);
        wheelOuter.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
        wheelOuter.style.borderTopWidth = 13;
        wheelOuter.style.borderBottomWidth = 13;
        wheelOuter.style.borderLeftWidth = 13;
        wheelOuter.style.borderRightWidth = 13;
        wheelOuter.style.borderTopColor = v.wheel;
        wheelOuter.style.borderBottomColor = v.wheel;
        wheelOuter.style.borderLeftColor = v.wheel;
        wheelOuter.style.borderRightColor = v.wheel;
        wheelOuter.style.borderTopLeftRadius = new Length(50, LengthUnit.Percent);
        wheelOuter.style.borderTopRightRadius = new Length(50, LengthUnit.Percent);
        wheelOuter.style.borderBottomLeftRadius = new Length(50, LengthUnit.Percent);
        wheelOuter.style.borderBottomRightRadius = new Length(50, LengthUnit.Percent);
        root.Add(wheelOuter);

        var hub = MakeRect(new Color(0.10f, 0.10f, 0.11f), 46, 30, 8);
        SetPosition(hub, 38, 38, 46, 30);
        wheelOuter.Add(hub);
        var spokeL = MakeRect(v.wheel, 26, 12, 4);
        SetPosition(spokeL, 47, 0, 26, 12);
        wheelOuter.Add(spokeL);
        var spokeR = MakeRect(v.wheel, 26, 12, 4);
        SetPosition(spokeR, 47, 96, 26, 12);
        wheelOuter.Add(spokeR);

        // Центральная консоль с рычагом КПП
        var console = new VisualElement();
        SetPosition(console, 196, 292, 76, 164);
        console.style.backgroundColor = v.console;
        SetRadius(console, 10);
        root.Add(console);
        var knob = MakeRect(new Color(0.06f, 0.06f, 0.07f), 22, 34, 8);
        SetPosition(knob, 8, 27, 22, 34);
        console.Add(knob);
        var consoleTrim = MakeRect(v.dashAccent, 60, 3, 2);
        SetPosition(consoleTrim, 60, 8, 60, 3);
        console.Add(consoleTrim);

        // Сиденья (водитель и пассажир) с подголовниками и строчкой
        AddSeat(root, 60, 236, 268, v);
        AddSeat(root, 400, 236, 268, v);
    }

    private static void AddSeat(VisualElement parent, float left, float headTop, float seatTop, InteriorVariant v)
    {
        var head = MakeRect(v.seats, 70, 34, 12);
        SetPosition(head, headTop, left + 55, 70, 34);
        parent.Add(head);

        var seat = MakeRect(v.seats, 180, 126, 26);
        SetPosition(seat, seatTop, left, 180, 126);
        parent.Add(seat);

        // Строчка/вставка
        var stitch = MakeRect(v.seatAccent, 150, 4, 2);
        SetPosition(stitch, seatTop + 52, left + 15, 150, 4);
        parent.Add(stitch);
    }
}
