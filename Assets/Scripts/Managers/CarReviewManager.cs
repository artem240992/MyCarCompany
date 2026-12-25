using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

/// <summary>
/// Генерирует отзывы о машинах на основе состояния рынка: цены и себестоимости,
/// спроса, рейтинга машины и конкурентов. Отзыв создается при выпуске новой
/// модификации и ежемесячном обновлении.
/// Также отвечает за влияние отзывов на спрос: рейтинг, ответы компании,
/// автожурнал (пресса) и жалобы на надёжность.
/// Поддерживает сохранение и загрузку полного состояния.
/// </summary>
public class CarReviewManager
{
    public static CarReviewManager Instance { get; private set; }

    /// <summary>Сброс синглтона — для тестов.</summary>
    public static void ResetInstance()
    {
        Instance = null;
    }

    /// <summary>Полный сброс состояния для новой партии: отзывы, goodwill, пресса, жалобы.</summary>
    public void ResetState()
    {
        _reviews.Clear();
        _goodwill.Clear();
        _pressBoost.Clear();
        _reliabilityComplaints.Clear();
        _monthsSincePress = 0;
    }

    private readonly Dictionary<string, List<CarReview>> _reviews = new();
    private const int MaxReviewsPerCar = 30;

    // Провайдеры — подключаются из UIManager (там есть доступ к economy и carCards)
    private Func<IEnumerable<CarBlueprint>> _carProvider;
    private Func<float> _totalPriceModifier = () => 1f;
    private Func<IEnumerable<CarBlueprint>> _competitorProvider;

    public CarReviewManager()
    {
        Instance = this;
    }

    public void SetCarProvider(Func<IEnumerable<CarBlueprint>> provider) => _carProvider = provider;
    public void SetEconomySource(Func<float> totalPriceModifier) => _totalPriceModifier = totalPriceModifier;
    public void SetCompetitorProvider(Func<IEnumerable<CarBlueprint>> provider) => _competitorProvider = provider;

    // ---------- Публичный API ----------

    /// <summary>Вызывать при выпуске новой модификации машины.</summary>
    public void OnModificationReleased(CarBlueprint car)
    {
        if (car == null) return;
        GenerateReviews(car, 3 + Random.Range(0, 4)); // 3-6 отзывов
        Debug.Log($"[Reviews] Вышла модификация {car.GetDisplayName()} — отзывов всего: {_reviews[car.carName].Count}");
    }

    /// <summary>Ежемесячное обновление: рынок дописывает отзывы, тикает пресса.</summary>
    public void OnMonthChanged()
    {
        // Пресса тикает всегда, даже без провайдера машин
        _monthsSincePress++;
        if (_monthsSincePress >= 3)
        {
            _monthsSincePress = 0;
            AwardPressBoost();
        }

        // Тик оставшихся месяцев славы у победителей журнала
        foreach (var key in new List<string>(_pressBoost.Keys))
            if (--_pressBoost[key] <= 0) _pressBoost.Remove(key);

        var cars = _carProvider?.Invoke();
        if (cars == null) return;

        foreach (var car in cars)
        {
            if (car == null) continue;
            if (Random.value < 0.5f)
                GenerateReviews(car, 1 + Random.Range(0, 2));
        }
    }

    public IReadOnlyList<CarReview> GetReviews(string carName)
    {
        // Null/пустое имя — не ключ словаря, а валидный «нет отзывов».
        // Без этой проверки Dictionary.TryGetValue(null) бросает ArgumentNullException.
        if (string.IsNullOrEmpty(carName) || !_reviews.TryGetValue(carName, out var list))
            return (IReadOnlyList<CarReview>)Array.Empty<CarReview>();
        return list;
    }

    public float GetAverageRating(string carName)
    {
        var list = GetReviews(carName);
        if (list.Count == 0) return 0f;
        return (float)list.Average(r => r.rating);
    }

    // ---------- Ядро генерации ----------

    private void GenerateReviews(CarBlueprint car, int count)
    {
        if (car == null || string.IsNullOrEmpty(car.carName)) return;

        if (!_reviews.TryGetValue(car.carName, out var list))
        {
            list = new List<CarReview>();
            _reviews[car.carName] = list;
        }

        var market = EvaluateMarketState(car);
        var gt = UnityEngine.Object.FindAnyObjectByType<GameTimeManager>();
        int month = gt != null ? gt.currentMonth : 1;
        int year = gt != null ? gt.currentYear : 2026;

        for (int i = 0; i < count; i++)
        {
            int rating = RollRating(market);
            var review = new CarReview
            {
                authorName = GetRandomAuthor(),
                rating = rating,
                text = ComposeReviewText(rating, market, car),
                month = month,
                year = year,
                carName = car.carName
            };
            list.Add(review);
            RegisterComplaint(car.carName, review);
        }

        while (list.Count > MaxReviewsPerCar)
            list.RemoveAt(0);
    }

    private (float demand, float priceFairness, float quality, float competitorPressure) EvaluateMarketState(CarBlueprint car)
    {
        float cost = 0f, finalPrice = 0f;
        if (_ui != null)
        {
            var stats = _ui.CalculateCurrentStats(car);
            cost = stats.cost;
            finalPrice = stats.price;
        }

        // Справедливость цены: 1.0 — идеал, 0 — переплата вдвое и больше
        float reasonablePrice = Mathf.Max(cost * 1.4f, 1f);
        float priceFairness = Mathf.Clamp01(1f - Mathf.Abs(finalPrice - reasonablePrice) / reasonablePrice * 0.9f);

        float demand = car.CurrentDemandMultiplier;

        float totalMod = _totalPriceModifier();
        int stars = car.GetStarRating(totalMod);
        float quality = stars / 5f;

        // Давление конкурентов: чем выгоднее чужие машины, тем жёстче отзывы
        float competitorPressure = 0.3f;
        var rivals = _competitorProvider?.Invoke();
        if (rivals != null)
        {
            var rivalList = rivals.Where(r => r != null).ToList();
            if (rivalList.Count > 0)
            {
                float bestRivalValue = 0f;
                foreach (var rival in rivalList)
                {
                    float rivalPrice = rival.currentPrice;
                    if (rivalPrice <= 0f) continue;
                    bestRivalValue = Mathf.Max(bestRivalValue, rival.GetStarRating(totalMod) / rivalPrice);
                }
                float myValue = (stars + 1f) / Mathf.Max(finalPrice, 1f);
                competitorPressure = Mathf.Clamp01(bestRivalValue / Mathf.Max(myValue, 0.0001f) * 0.6f);
            }
        }

        return (demand, priceFairness, quality, competitorPressure);
    }

    private int RollRating((float demand, float priceFairness, float quality, float competitorPressure) m)
    {
        float score = m.quality * 0.45f + m.priceFairness * 0.30f
                    + Mathf.Clamp01(m.demand) * 0.15f + (1f - m.competitorPressure) * 0.10f;
        float r = Random.value * 0.35f + score * 0.9f;

        if (r >= 1.0f) return 5;
        if (r >= 0.78f) return 4;
        if (r >= 0.52f) return 3;
        if (r >= 0.26f) return 2;
        return 1;
    }

    // ---------- Тексты ----------

    // Маркеры жалоб на надёжность — ловятся RegisterComplaint
    private static readonly string[] ReliabilityComplaints =
    {
        "Надёжность хромает — через месяц эксплуатации дал о себе знать стук в двигателе.",
        "Через пару недель заглохла на светофоре. Надёжность под вопросом.",
        "Что-то стучит в подвеске с первых дней. Надёжность хромает, чинить одни разочарования.",
        "Машина начала глохнуть на холодную. За такие деньги ждёшь надёжности, а не лотереи."
    };

    private string ComposeReviewText(int rating, (float demand, float priceFairness, float quality, float competitorPressure) m, CarBlueprint car)
    {
        string trim = car.selectedTrimName ?? "базовая";
        string engine = car.engineDesign != null ? car.engineDesign.engineName : "стандартный";

        switch (rating)
        {
            case 5:
                return Pick(new[] {
                    $"Лучшее соотношение цены и качества на рынке. {trim} комплектация — огонь!",
                    "Проездил месяц — ни одной претензии. Дорого, но того стоит.",
                    $"Двигатель ({engine}) тянет отлично, салон удобный. Рекомендую всем.",
                    "Наконец-то конкурент с нормальным качеством сборки. Беру второй для жены."
                });
            case 4:
                return Pick(new[] {
                    m.priceFairness < 0.6f
                        ? "Хорошая машина, но переплата заметна. Ждал скидку — дождался, доволен."
                        : "Хорошая машина за свои деньги. Мелкие огрехи есть, но не критично.",
                    $"Комплектация {trim} удачная. Поездил — претензий почти нет.",
                    "Качество на уровне, сервис порадовал. Минус звезда за цену обслуживания."
                });
            case 3:
                return Pick(new[] {
                    m.priceFairness < 0.5f
                        ? "Цена завышена для этого уровня. За такие деньги конкуренты дают больше."
                        : "Нормально, но без восторгов. Ожидал большего за эту сумму.",
                    m.demand < 0.8f
                        ? "Машину видно редко на дорогах — что-то с ней не так, рынок голосует рублём."
                        : "Средненько. Едет, не ломается, но и не восторг.",
                    $"Конкуренты в этом классе интереснее. {car.GetDisplayName()} не выделяется."
                });
            case 2:
                return Pick(new[] {
                    "Разочарован. За эти деньги ожидал совсем другого уровня.",
                    m.quality < 0.5f
                        ? "Качество сборки подвело. Слышны скрипы, ощущение дешевизны."
                        : "По бумагам хорошо, на практике — грустно.",
                    "Не советую. Дорого и сыро. Подожду следующую версию.",
                    Pick(ReliabilityComplaints) // каждая вторая «двойка» может быть жалобой
                });
            default:
                return Pick(new[] {
                    "Крайне недоволен покупкой. Деньги на ветер.",
                    "Цена вообще не соответствует качеству. Возвращаюсь к конкурентам.",
                    "Самая слабая машина в классе. Не покупайте.",
                    Pick(ReliabilityComplaints)
                });
        }
    }

    private string Pick(string[] arr) => arr[Random.Range(0, arr.Length)];

    private string GetRandomAuthor()
    {
        string[] names = {
            "Дмитрий К.", "Анна С.", "Максим В.", "Ольга П.", "Сергей Л.",
            "Ирина М.", "Павел Ж.", "Екатерина Т.", "Артём Б.", "Наталья Ф.",
            "Виктор Г.", "Мария Д.", "Роман Н.", "Юлия З.", "Кирилл А."
        };
        return names[Random.Range(0, names.Length)];
    }

    // Ссылка на UIManager — для расчёта статистики
    private UIManager _ui;
    public void SetUi(UIManager ui) => _ui = ui;

    // ---------- Влияние на спрос ----------

    /// <summary>
    /// Суммарное влияние отзывов на спрос: рейтинг, репутация ответов, пресса, жалобы.
    /// Подключается в CarBlueprint.CurrentDemandMultiplier:
    /// return baseDemand * newsMultiplier * (CarReviewManager.Instance?.GetReviewDemandModifier(this) ?? 1f);
    /// </summary>
    public float GetReviewDemandModifier(CarBlueprint car)
    {
        if (car == null || string.IsNullOrEmpty(car.carName)) return 1f;

        var reviews = GetReviews(car.carName);
        if (reviews.Count < 3) return 1f; // рынок ещё не собрал статистику

        float stars = GetAverageRating(car.carName); // средняя уже в шкале звёзд 1–5
        float tier = stars >= 4.5f ? 1.15f
                   : stars < 2f    ? 0.70f
                   : Mathf.Lerp(0.70f, 1.15f, (stars - 2f) / 2.5f);

        float total = tier * GetGoodwillModifier(car.carName)
                          * GetPressModifier(car.carName)
                          * GetComplaintModifier(car.carName);

        return Mathf.Clamp(total, 0.5f, 1.4f); // страховка от сумасшедших комбинаций
    }

    // ---------- Ответы компании на отзывы ----------

    private readonly Dictionary<string, float> _goodwill = new Dictionary<string, float>();

    public string[] GetResponseOptions() => new[]
    {
        "Извиниться и дать скидку на следующую покупку", // удачный
        "Объяснить клиенту, как пользоваться опцией",   // нейтральный
        "Найти виновного среди сотрудников"             // провальный
    };

    public void RespondToReview(string carName, int reviewIdx, int optionIdx)
    {
        if (string.IsNullOrEmpty(carName)) return;

        var reviews = GetReviews(carName);
        if (reviewIdx < 0 || reviewIdx >= reviews.Count) return;

        var r = reviews[reviewIdx];
        if (r.companyResponded) return; // дважды на один отзыв отвечать нельзя

        r.companyResponded = true;
        r.responseIndex = optionIdx;

        float delta = optionIdx switch { 0 => +0.04f, 1 => +0.02f, _ => -0.05f };
        _goodwill.TryGetValue(carName, out float g);
        _goodwill[carName] = Mathf.Clamp(g + delta, -0.15f, 0.15f);
    }

    public float GetGoodwillModifier(string carName) =>
        string.IsNullOrEmpty(carName) || !_goodwill.TryGetValue(carName, out float g) ? 1f : 1f + g;

    /// <summary>Индекс негативного отзыва без ответа — для кнопки «Ответить» в UI. -1, если таких нет.</summary>
    public int GetUnansweredNegativeReviewIndex(string carName)
    {
        var list = GetReviews(carName);
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].rating <= 2 && !list[i].companyResponded) return i;
        }
        return -1;
    }

    // ---------- Пресса: автожурнал ----------

    private int _monthsSincePress = 0;
    private readonly Dictionary<string, int> _pressBoost = new Dictionary<string, int>();
    private const int PressIntervalMonths = 3;
    private const int PressBoostMonths = 2;
    private const float PressBoostFactor = 1.10f;

    /// <summary>Раз в PressIntervalMonths журнал называет лучшую машину сезона — буст спроса на PressBoostMonths.</summary>
    private void AwardPressBoost()
    {
        if (_carProvider == null) return;

        string best = null;
        float bestAvg = 0f;
        foreach (var car in _carProvider())
        {
            if (car == null || string.IsNullOrEmpty(car.carName)) continue;
            if (GetReviews(car.carName).Count < 3) continue;
            float avg = GetAverageRating(car.carName);
            if (avg > bestAvg) { bestAvg = avg; best = car.carName; }
        }

        if (best != null)
        {
            _pressBoost[best] = PressBoostMonths;
            Debug.Log($"[Reviews] Автожурнал назвал {best} лучшим автомобилем сезона! Спрос +{Mathf.RoundToInt((PressBoostFactor - 1f) * 100)}%.");
        }
    }

    public float GetPressModifier(string carName) =>
        !string.IsNullOrEmpty(carName) && _pressBoost.TryGetValue(carName, out int m) && m > 0
            ? PressBoostFactor : 1f;

    // ---------- Жалобы на надёжность ----------

    private readonly Dictionary<string, int> _reliabilityComplaints = new Dictionary<string, int>();

    /// <summary>Вызывать в момент генерации отзыва: считает жалобы на надёжность по маркерам в тексте.</summary>
    private void RegisterComplaint(string carName, CarReview r)
    {
        if (r.rating > 2) return;
        string t = r.text.ToLowerInvariant();
        if (t.Contains("надёжн") || t.Contains("стук") || t.Contains("глохн") || t.Contains("ломает"))
        {
            _reliabilityComplaints.TryGetValue(carName, out int c);
            _reliabilityComplaints[carName] = c + 1;
        }
    }

    /// <summary>3+ жалобы на надёжность → спрос −15%, пока игрок не починится.</summary>
    public float GetComplaintModifier(string carName) =>
        !string.IsNullOrEmpty(carName) && _reliabilityComplaints.TryGetValue(carName, out int c) && c >= 3
            ? 0.85f : 1f;

    /// <summary>Вызывать при улучшении уровня двигателя или платформы — жалобы сняты, спрос восстановится.</summary>
    public void ClearReliabilityComplaints(string carName) => _reliabilityComplaints.Remove(carName);

    // ---------- Сохранение и загрузка ----------

    /// <summary>Снимок полного состояния: отзывы, goodwill, пресса, жалобы, фаза прессы.</summary>
    public CarReviewsSaveData CaptureState()
    {
        var data = new CarReviewsSaveData { monthsSincePress = _monthsSincePress };

        foreach (var kv in _reviews)
            foreach (var r in kv.Value)
                data.reviews.Add(new CarReviewEntry
                {
                    carName = kv.Key,
                    authorName = r.authorName,
                    rating = r.rating,
                    text = r.text,
                    month = r.month,
                    year = r.year,
                    companyResponded = r.companyResponded,
                    responseIndex = r.responseIndex
                });

        foreach (var kv in _goodwill) { data.goodwillKeys.Add(kv.Key); data.goodwillValues.Add(kv.Value); }
        foreach (var kv in _pressBoost) { data.pressKeys.Add(kv.Key); data.pressMonthsLeft.Add(kv.Value); }
        foreach (var kv in _reliabilityComplaints) { data.complaintKeys.Add(kv.Key); data.complaintCounts.Add(kv.Value); }
        return data;
    }

    /// <summary>Восстановление состояния из сейва. Старые сейвы (reviewsState == null) переживает без ошибок.</summary>
    public void RestoreState(CarReviewsSaveData data)
    {
        _reviews.Clear();
        _goodwill.Clear();
        _pressBoost.Clear();
        _reliabilityComplaints.Clear();

        if (data == null) return;

        foreach (var e in data.reviews)
        {
            if (e == null || string.IsNullOrEmpty(e.carName)) continue;
            if (!_reviews.TryGetValue(e.carName, out var list))
            {
                list = new List<CarReview>();
                _reviews[e.carName] = list;
            }

            list.Add(new CarReview
            {
                authorName = e.authorName,
                rating = e.rating,
                text = e.text,
                month = e.month,
                year = e.year,
                carName = e.carName,
                companyResponded = e.companyResponded,
                responseIndex = e.responseIndex
            });

            while (list.Count > MaxReviewsPerCar) list.RemoveAt(0);
        }

        for (int i = 0; i < data.goodwillKeys.Count && i < data.goodwillValues.Count; i++)
            _goodwill[data.goodwillKeys[i]] = data.goodwillValues[i];

        for (int i = 0; i < data.pressKeys.Count && i < data.pressMonthsLeft.Count; i++)
            if (data.pressMonthsLeft[i] > 0)
                _pressBoost[data.pressKeys[i]] = data.pressMonthsLeft[i];

        for (int i = 0; i < data.complaintKeys.Count && i < data.complaintCounts.Count; i++)
            if (data.complaintCounts[i] > 0)
                _reliabilityComplaints[data.complaintKeys[i]] = data.complaintCounts[i];

        _monthsSincePress = data.monthsSincePress;
    }

    // ---------- UI ----------

    public VisualElement BuildReviewsSection(CarBlueprint car, bool isDarkTheme)
    {
        Color panelBg  = isDarkTheme ? new Color(0.20f, 0.21f, 0.24f) : new Color(0.96f, 0.97f, 0.98f);
        Color border   = isDarkTheme ? new Color(0.28f, 0.30f, 0.33f) : new Color(0.88f, 0.88f, 0.90f);
        Color textMain = isDarkTheme ? Color.white : new Color(0.12f, 0.13f, 0.15f);
        Color textMuted = isDarkTheme ? new Color(0.62f, 0.64f, 0.66f) : new Color(0.45f, 0.47f, 0.50f);
        Color starGold = new Color(1f, 0.84f, 0.25f);
        Color buttonGreen = new Color(0.30f, 0.55f, 0.35f);

        var section = new VisualElement();
        section.style.marginBottom = 12;

        var cap = new Label("💬 Отзывы покупателей");
        cap.style.fontSize = 13;
        cap.style.unityFontStyleAndWeight = FontStyle.Bold;
        cap.style.color = textMain;
        cap.style.marginBottom = 6;
        section.Add(cap);

        var reviews = GetReviews(car.carName);
        if (reviews.Count == 0)
        {
            var empty = new Label("Пока никто не оставил отзыв — выпустите модификацию и рынок заговорит.");
            empty.style.fontSize = 12;
            empty.style.color = textMuted;
            var emptyPanel = new VisualElement();
            emptyPanel.style.backgroundColor = panelBg;
            emptyPanel.style.paddingTop = 8; emptyPanel.style.paddingBottom = 8;
            emptyPanel.style.paddingLeft = 12; emptyPanel.style.paddingRight = 12;
            emptyPanel.style.borderTopLeftRadius = 10; emptyPanel.style.borderTopRightRadius = 10;
            emptyPanel.style.borderBottomLeftRadius = 10; emptyPanel.style.borderBottomRightRadius = 10;
            emptyPanel.style.borderBottomWidth = 1; emptyPanel.style.borderTopWidth = 1;
            emptyPanel.style.borderLeftWidth = 1; emptyPanel.style.borderRightWidth = 1;
            emptyPanel.style.borderBottomColor = border; emptyPanel.style.borderTopColor = border;
            emptyPanel.style.borderLeftColor = border; emptyPanel.style.borderRightColor = border;
            emptyPanel.Add(empty);
            section.Add(emptyPanel);
            return section;
        }

        float avg = GetAverageRating(car.carName);
        int fullStars = Mathf.FloorToInt(avg + 0.5f);
        var avgRow = new VisualElement();
        avgRow.style.flexDirection = FlexDirection.Row;
        avgRow.style.alignItems = Align.Center;
        avgRow.style.marginBottom = 6;

        var avgLabel = new Label($"Средняя оценка: {avg:F1} ");
        avgLabel.style.fontSize = 12;
        avgLabel.style.color = textMain;
        avgRow.Add(avgLabel);

        var starsLabel = new Label(new string('★', fullStars) + new string('☆', 5 - fullStars));
        starsLabel.style.fontSize = 13;
        starsLabel.style.color = starGold;
        avgRow.Add(starsLabel);

        var countLabel = new Label($"  ({reviews.Count} отз.)");
        countLabel.style.fontSize = 11;
        countLabel.style.color = textMuted;
        avgRow.Add(countLabel);
        section.Add(avgRow);

        var panel = new VisualElement();
        panel.style.backgroundColor = panelBg;
        panel.style.paddingTop = 8; panel.style.paddingBottom = 8;
        panel.style.paddingLeft = 12; panel.style.paddingRight = 12;
        panel.style.borderTopLeftRadius = 10; panel.style.borderTopRightRadius = 10;
        panel.style.borderBottomLeftRadius = 10; panel.style.borderBottomRightRadius = 10;
        panel.style.borderBottomWidth = 1; panel.style.borderTopWidth = 1;
        panel.style.borderLeftWidth = 1; panel.style.borderRightWidth = 1;
        panel.style.borderBottomColor = border; panel.style.borderTopColor = border;
        panel.style.borderLeftColor = border; panel.style.borderRightColor = border;

        int start = Mathf.Max(0, reviews.Count - 3);
        for (int i = reviews.Count - 1; i >= start; i--)
        {
            var r = reviews[i];

            var row = new VisualElement();
            row.style.marginBottom = 6;

            var header = new Label($"{r.authorName}  {new string('★', r.rating)}{new string('☆', 5 - r.rating)}  ·  {r.DateLabel}");
            header.style.fontSize = 11;
            header.style.color = r.rating >= 4 ? starGold : (r.rating >= 3 ? textMuted : new Color(0.95f, 0.45f, 0.45f));
            header.style.marginBottom = 2;
            row.Add(header);

            var text = new Label(r.text);
            text.style.fontSize = 12;
            text.style.color = textMain;
            text.style.whiteSpace = WhiteSpace.Normal;
            row.Add(text);

            // Ответ компании под отзывом
            if (r.companyResponded && r.responseIndex >= 0 && r.responseIndex < GetResponseOptions().Length)
            {
                var respLabel = new Label($"↳ Ответ компании: {GetResponseOptions()[r.responseIndex]}");
                respLabel.style.fontSize = 11;
                respLabel.style.color = textMuted;
                respLabel.style.whiteSpace = WhiteSpace.Normal;
                respLabel.style.marginTop = 2;
                row.Add(respLabel);
            }
            else if (r.rating <= 2)
            {
                int idx = i; // реальный индекс отзыва в списке
                var respondBtn = new Button(() =>
                {
                    Debug.Log($"[Reviews] Кнопка «Ответить» нажата: {car.carName} #{idx}");
                    OnRespondRequested?.Invoke(car.carName, idx); // событие оставляем — UIManager может слушать
                    ShowResponseChoice(panel, row, car, idx);
                })
                {
                    text = "Ответить"
                };
                respondBtn.style.fontSize = 11;
                respondBtn.style.backgroundColor = buttonGreen;
                respondBtn.style.color = Color.white;
                respondBtn.style.borderTopLeftRadius = 6; respondBtn.style.borderTopRightRadius = 6;
                respondBtn.style.borderBottomLeftRadius = 6; respondBtn.style.borderBottomRightRadius = 6;
                respondBtn.style.paddingTop = 3; respondBtn.style.paddingBottom = 3;
                respondBtn.style.paddingLeft = 8; respondBtn.style.paddingRight = 8;
                respondBtn.style.marginTop = 2;
                respondBtn.style.alignSelf = Align.FlexStart;
                row.Add(respondBtn);
            }

            panel.Add(row);
        }

        section.Add(panel);
        return section;
    }

    /// <summary>Инлайн-выбор варианта ответа под негативным отзывом. Самодостаточен:
    /// не требует подписчика в UIManager.</summary>
    private void ShowResponseChoice(VisualElement panel, VisualElement row, CarBlueprint car, int reviewIdx)
    {
        // Защита от повторного клика: убираем прежний блок выбора
        panel.Query<VisualElement>(className: "review-response-choice").ForEach(e => e.RemoveFromHierarchy());

        var options = GetResponseOptions();
        var choice = new VisualElement();
        choice.AddToClassList("review-response-choice");
        choice.style.flexDirection = FlexDirection.Column;
        choice.style.marginTop = 4;

        for (int i = 0; i < options.Length; i++)
        {
            int optIdx = i; // локальный захват для лямбды
            var btn = new Button(() =>
            {
                RespondToReview(car.carName, reviewIdx, optIdx);
                Debug.Log($"[Reviews] Ответ на отзыв {car.carName} #{reviewIdx}: «{options[optIdx]}»");
                // Перерисовка: секция пересоберётся и покажет «↳ Ответ компании»
                UIManager.Instance?.RefreshCarList();
            })
            {
                text = options[i]
            };
            btn.style.fontSize = 11;
            btn.style.backgroundColor = new Color(0.30f, 0.55f, 0.35f);
            btn.style.color = Color.white;
            btn.style.borderTopLeftRadius = 6; btn.style.borderTopRightRadius = 6;
            btn.style.borderBottomLeftRadius = 6; btn.style.borderBottomRightRadius = 6;
            btn.style.paddingTop = 3; btn.style.paddingBottom = 3;
            btn.style.paddingLeft = 8; btn.style.paddingRight = 8;
            btn.style.marginTop = 2;
            btn.style.alignSelf = Align.FlexStart;
            choice.Add(btn);
        }

        panel.Add(choice);
    }

    /// <summary>UI подписывается: пользователь выбрал негативный отзыв для ответа. Открывает окно с GetResponseOptions().</summary>
    public event Action<string, int> OnRespondRequested;

    // ---------- Хелперы для тестов ----------

    /// <summary>Только для тестов: добавляет готовый отзыв напрямую, минуя генерацию рынка.</summary>
    public void AddReviewForTests(CarReview review)
    {
        if (review == null || string.IsNullOrEmpty(review.carName)) return;
        if (!_reviews.TryGetValue(review.carName, out var list))
        {
            list = new List<CarReview>();
            _reviews[review.carName] = list;
        }
        list.Add(review);
        RegisterComplaint(review.carName, review);
        while (list.Count > MaxReviewsPerCar) list.RemoveAt(0);
    }

    /// <summary>Только для тестов: немедленно разыграть награду автожурнала, не дожидаясь цикла.</summary>
    public void ForcePressAwardForTests() => AwardPressBoost();

    /// <summary>Только для тестов: восстановить состояние из данных сейва.</summary>
    public void RestoreStateForTests(CarReviewsSaveData data) => RestoreState(data);
}

// ---------- DTO для сохранения ----------

[Serializable]
public class CarReviewEntry
{
    public string carName;
    public string authorName;
    public int rating;
    public string text;
    public int month;
    public int year;
    public bool companyResponded;
    public int responseIndex;
}

[Serializable]
public class CarReviewsSaveData
{
    public List<CarReviewEntry> reviews = new();
    public List<string> goodwillKeys = new();
    public List<float> goodwillValues = new();
    public List<string> pressKeys = new();
    public List<int> pressMonthsLeft = new();
    public List<string> complaintKeys = new();
    public List<int> complaintCounts = new();
    public int monthsSincePress;
}
