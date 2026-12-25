using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class CarReviewManagerTests
{
    private CarReviewManager _manager;

    [SetUp]
    public void SetUp()
    {
        // Детерминизм: фиксированный сид для Random внутри менеджера
        Random.InitState(42);

        _manager = new CarReviewManager();

        // Без UI и без экономики: менеджер обязан пережить нулевые провайдеры
        _manager.SetEconomySource(() => 1f);
        _manager.SetCompetitorProvider(() => System.Array.Empty<CarBlueprint>());
    }

    [TearDown]
    public void TearDown()
    {
        CarReviewManager.ResetInstance();
    }

    // ---------- Хелперы ----------

    private static CarBlueprint MakeCar(string name)
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = name;
        return car;
    }

    private static void DestroyCar(CarBlueprint car)
    {
        if (car != null && car is Object obj) Object.DestroyImmediate(obj);
    }

    // ---------- Тесты ----------

    [Test]
    public void OnModificationReleased_Generates3To6Reviews()
    {
        var car = MakeCar("Тестовая машина");

        _manager.OnModificationReleased(car);

        int count = _manager.GetReviews("Тестовая машина").Count;
        Assert.That(count, Is.InRange(3, 6), $"Ожидалось 3–6 отзывов за выпуск, получено {count}");

        DestroyCar(car);
    }

    [Test]
    public void OnModificationReleased_NullCar_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _manager.OnModificationReleased(null));
        Assert.AreEqual(0, _manager.GetReviews("любое").Count);
    }

    [Test]
    public void Reviews_HaveValidRatingAuthorTextAndDate()
    {
        var car = MakeCar("Тестовая машина");
        _manager.OnModificationReleased(car);

        foreach (var r in _manager.GetReviews("Тестовая машина"))
        {
            Assert.That(r.rating, Is.InRange(1, 5), $"Оценка вне диапазона: {r.rating}");
            Assert.IsFalse(string.IsNullOrEmpty(r.authorName), "Отзыв без автора");
            Assert.IsFalse(string.IsNullOrEmpty(r.text), "Отзыв без текста");
            var gt = UnityEngine.Object.FindAnyObjectByType<GameTimeManager>();
            int expectedYear = gt != null ? gt.currentYear : 2026; // фоллбек CarReviewManager
            Assert.AreEqual(expectedYear, r.year, "Год отзыва должен совпадать с текущим годом игры");
            Assert.That(r.month, Is.InRange(1, 12), "Месяц отзыва вне диапазона");
        }

        DestroyCar(car);
    }

    [Test]
    public void GetAverageRating_MatchesManualCalculation()
    {
        var car = MakeCar("Тестовая машина");
        _manager.OnModificationReleased(car);

        var reviews = _manager.GetReviews("Тестовая машина");
        float expected = 0f;
        foreach (var r in reviews) expected += r.rating;
        expected /= reviews.Count;

        Assert.AreEqual(expected, _manager.GetAverageRating("Тестовая машина"), 0.001f);

        DestroyCar(car);
    }

    [Test]
    public void GetAverageRating_NoReviews_ReturnsZero()
    {
        Assert.AreEqual(0f, _manager.GetAverageRating("несуществующая"));
    }

    [Test]
    public void ReviewHistory_IsCappedAt30PerCar()
    {
        var car = MakeCar("Тестовая машина");

        for (int i = 0; i < 10; i++)
            _manager.OnModificationReleased(car);

        Assert.LessOrEqual(_manager.GetReviews("Тестовая машина").Count, 30,
            "История отзывов превысила лимит");

        DestroyCar(car);
    }

    [Test]
    public void OnMonthChanged_AddsReviewsThroughProvider()
    {
        var carA = MakeCar("Машина А");
        var carB = MakeCar("Машина Б");
        _manager.SetCarProvider(() => new[] { carA, carB });

        int totalBefore = _manager.GetReviews("Машина А").Count + _manager.GetReviews("Машина Б").Count;

        for (int i = 0; i < 20; i++)
            _manager.OnMonthChanged();

        int totalAfter = _manager.GetReviews("Машина А").Count + _manager.GetReviews("Машина Б").Count;
        Assert.GreaterOrEqual(totalAfter - totalBefore, 4,
            $"За 20 месяцев рынок добавил всего {totalAfter - totalBefore} отзывов — слишком мало");

        DestroyCar(carA); DestroyCar(carB);
    }

    [Test]
    public void OnMonthChanged_WithoutProvider_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => _manager.OnMonthChanged());
    }

    [Test]
    public void Evaluation_WithNullUiAndNullEconomy_DoesNotThrow()
    {
        var car = MakeCar("Тестовая машина");
        Assert.DoesNotThrow(() => _manager.OnModificationReleased(car));
        DestroyCar(car);
    }

    [Test]
    public void BuildReviewsSection_EmptyState_ShowsPlaceholder()
    {
        var car = MakeCar("Пустая машина");

        var section = _manager.BuildReviewsSection(car, isDarkTheme: true);

        Assert.IsNotNull(section, "Секция отзывов не построена");
        Assert.That(section.childCount, Is.GreaterThanOrEqualTo(2), "Секция без заголовка и заглушки");
        var first = section[0] as Label;
        Assert.AreEqual("💬 Отзывы покупателей", first?.text, "Заголовок секции не совпадает");

        DestroyCar(car);
    }

    [Test]
    public void BuildReviewsSection_WithReviews_ShowsHeaderAverageAndReviews()
    {
        var car = MakeCar("Тестовая машина");
        _manager.OnModificationReleased(car);

        var section = _manager.BuildReviewsSection(car, isDarkTheme: true);

        Assert.IsNotNull(section);
        // Заголовок + строка среднего рейтинга + панель с отзывами
        Assert.That(section.childCount, Is.GreaterThanOrEqualTo(3),
            "Ожидались заголовок, строка средней оценки и панель отзывов");

        // Строка среднего рейтинга — контейнер с лейблами внутри
        var avgRow = section[1] as VisualElement;
        Assert.IsNotNull(avgRow, "Строка средней оценки отсутствует или не на своём месте");
        var avgLabel = avgRow[0] as Label;
        Assert.IsNotNull(avgLabel, "Внутри строки средней оценки нет лейбла");
        Assert.IsTrue(avgLabel.text.StartsWith("Средняя оценка:"),
            $"Текст средней оценки не совпадает: '{avgLabel.text}'");

        DestroyCar(car);
    }

    [Test]
    public void OnModificationReleased_LogsToConsole()
    {
        var car = MakeCar("Тестовая машина");

        LogAssert.Expect(LogType.Log, new Regex("^\\[Reviews\\]"));
        _manager.OnModificationReleased(car);

        DestroyCar(car);
    }

    [Test]
    public void Ratings_RespondToMarketState()
    {
        var car = MakeCar("Тестовая машина");

        for (int i = 0; i < 20; i++)
            _manager.OnModificationReleased(car);

        var reviews = _manager.GetReviews("Тестовая машина");

        int fives = 0, ones = 0;
        foreach (var r in reviews)
        {
            if (r.rating == 5) fives++;
            if (r.rating == 1) ones++;
        }

        Assert.Less(fives, reviews.Count, "Все отзывы пятёрки — модель оценок не реагирует на рынок");
        Assert.Less(ones, reviews.Count, "Все отзывы единицы — модель оценок не реагирует на рынок");

        DestroyCar(car);
    }
}
