using System;
using NUnit.Framework;
using UnityEngine;
using Random = UnityEngine.Random;

public class CarReviewDemandTests
{
    private CarReviewManager _manager;
    private const string CarA = "Машина А";
    private const string CarB = "Машина Б";
    private const string ComplaintText = "Надёжность хромает — слышен стук в двигателе.";

    [SetUp]
    public void SetUp()
    {
        Random.InitState(42);
        CarReviewManager.ResetInstance();
        _manager = new CarReviewManager();
        _manager.SetEconomySource(() => 1f);
        _manager.SetCarProvider(() => Array.Empty<CarBlueprint>());
        _manager.SetCompetitorProvider(() => Array.Empty<CarBlueprint>());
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
        if (car != null) UnityEngine.Object.DestroyImmediate(car);
    }


    private static CarReview MakeReview(string carName, int rating, string text = "Норм машина, доехала.")
        => new CarReview { carName = carName, rating = rating, text = text, authorName = "Тестер", month = 1, year = 2026 };

    private void InjectRatings(string carName, params int[] ratings)
    {
        foreach (int r in ratings)
            _manager.AddReviewForTests(MakeReview(carName, r));
    }

    private void InjectTexts(string carName, params (int rating, string text)[] specs)
    {
        foreach (var (rating, text) in specs)
            _manager.AddReviewForTests(MakeReview(carName, rating, text));
    }

    // ---------- 1. Множитель спроса от рейтинга ----------

    [Test] public void DemandModifier_NoReviews_IsNeutral()
    {
        var car = MakeCar(CarA);
        Assert.AreEqual(1f, _manager.GetReviewDemandModifier(car), 0.001f);
        DestroyCar(car);
    }

    [Test] public void DemandModifier_FewerThanThreeReviews_IsNeutral()
    {
        InjectRatings(CarA, 5, 5); // рынка мало — не штрафуем
        var car = MakeCar(CarA);
        Assert.AreEqual(1f, _manager.GetReviewDemandModifier(car), 0.001f);
        DestroyCar(car);
    }

    [Test] public void DemandModifier_HighRating_GivesMaxBoost()
    {
        InjectRatings(CarA, 5, 5, 5, 5); // средняя 5.0 ≥ 4.5 → +15%
        var car = MakeCar(CarA);
        Assert.AreEqual(1.15f, _manager.GetReviewDemandModifier(car), 0.001f,
            "Этот тест ловит баг с делением средней на 2 — порог 4.5 звёзд был недостижим");
        DestroyCar(car);
    }

    [Test] public void DemandModifier_LowRating_GivesPenalty()
    {
        InjectRatings(CarA, 1, 1, 1, 1); // средняя 1.0 < 2 → −30%
        var car = MakeCar(CarA);
        Assert.AreEqual(0.70f, _manager.GetReviewDemandModifier(car), 0.001f);
        DestroyCar(car);
    }

    [Test] public void DemandModifier_MidRating_Interpolates()
    {
        InjectRatings(CarA, 3, 3, 3, 3); // средняя 3.0 → lerp на 0.4 → 0.70 + 0.45*0.4 = 0.88
        var car = MakeCar(CarA);
        Assert.AreEqual(0.88f, _manager.GetReviewDemandModifier(car), 0.001f);
        DestroyCar(car);
    }

    // ---------- 2. Ответы компании ----------

    [Test] public void RespondToReview_GoodChoice_IncreasesGoodwill()
    {
        InjectRatings(CarA, 1, 1, 1);
        _manager.RespondToReview(CarA, 0, 0);
        Assert.AreEqual(1.04f, _manager.GetGoodwillModifier(CarA), 0.001f);
    }

    [Test] public void RespondToReview_NeutralChoice_SmallIncrease()
    {
        InjectRatings(CarA, 1, 1, 1);
        _manager.RespondToReview(CarA, 0, 1);
        Assert.AreEqual(1.02f, _manager.GetGoodwillModifier(CarA), 0.001f);
    }

    [Test] public void RespondToReview_BadChoice_DecreasesGoodwill()
    {
        InjectRatings(CarA, 1, 1, 1);
        _manager.RespondToReview(CarA, 0, 2);
        Assert.AreEqual(0.95f, _manager.GetGoodwillModifier(CarA), 0.001f);
    }

    [Test] public void RespondToReview_TwiceOnSameReview_SecondIgnored()
    {
        InjectRatings(CarA, 1, 1, 1);
        _manager.RespondToReview(CarA, 0, 0);
        _manager.RespondToReview(CarA, 0, 0); // второй ответ на тот же отзыв отклонён
        Assert.AreEqual(1.04f, _manager.GetGoodwillModifier(CarA), 0.001f,
            "Повторный ответ не должен добавлять репутацию второй раз");
    }

    [Test] public void Goodwill_IsClampedAtMinus15Percent()
    {
        InjectRatings(CarA, 1, 1, 1, 1);
        for (int i = 0; i < 4; i++)
            _manager.RespondToReview(CarA, i, 2); // 4 провальных ответа: −20% → кламп −15%
        Assert.AreEqual(0.85f, _manager.GetGoodwillModifier(CarA), 0.001f);
    }

    [Test] public void RespondToReview_InvalidIndex_DoesNothing()
    {
        InjectRatings(CarA, 1, 1, 1);
        Assert.DoesNotThrow(() => _manager.RespondToReview(CarA, 100, 0));
        Assert.AreEqual(1f, _manager.GetGoodwillModifier(CarA), 0.001f);
    }

    [Test] public void UnansweredNegativeReviewIndex_FindsAndClearsAfterResponse()
    {
        InjectRatings(CarA, 5, 2, 3);
        int idx = _manager.GetUnansweredNegativeReviewIndex(CarA);
        Assert.AreEqual(1, idx, "Должен найтись негативный отзыв с индексом 1");

        _manager.RespondToReview(CarA, idx, 0);
        Assert.AreEqual(-1, _manager.GetUnansweredNegativeReviewIndex(CarA),
            "После ответа неразобранных негативных отзывов нет");
    }

    // ---------- 3. Пресса ----------

    [Test] public void Press_BestRatedCar_GetsBoost()
    {
        InjectRatings(CarA, 5, 5, 5);
        InjectRatings(CarB, 3, 3, 3);

        var carA = MakeCar(CarA);
        var carB = MakeCar(CarB);
        _manager.SetCarProvider(() => new[] { carA, carB });

        _manager.ForcePressAwardForTests();

        Assert.AreEqual(1.10f, _manager.GetPressModifier(CarA), 0.001f, "Лучшая машина должна получить буст");
        Assert.AreEqual(1f, _manager.GetPressModifier(CarB), 0.001f, "Остальные — нет");

        DestroyCar(carA); DestroyCar(carB);
    }

    [Test] public void Press_CarWithFewReviews_NotEligible()
    {
        InjectRatings(CarA, 5, 5); // меньше 3 отзывов — журнал не считает статистику
        var carA = MakeCar(CarA);
        _manager.SetCarProvider(() => new[] { carA });

        _manager.ForcePressAwardForTests();
        Assert.AreEqual(1f, _manager.GetPressModifier(CarA), 0.001f);
        DestroyCar(carA);
    }

    [Test] public void Press_Boost_ExpiresAfterTwoMonths()
    {
        InjectRatings(CarA, 5, 5, 5);
        var carA = MakeCar(CarA);
        _manager.SetCarProvider(() => new[] { carA });

        _manager.ForcePressAwardForTests();
        Assert.AreEqual(1.10f, _manager.GetPressModifier(CarA), 0.001f);

        // Пустой провайдер — только тик месяцев, без случайных отзывов
        _manager.SetCarProvider(() => Array.Empty<CarBlueprint>());

        _manager.OnMonthChanged(); // месяц 1 — буст ещё действует
        Assert.AreEqual(1.10f, _manager.GetPressModifier(CarA), 0.001f);

        _manager.OnMonthChanged(); // месяц 2 — буст истёк
        Assert.AreEqual(1f, _manager.GetPressModifier(CarA), 0.001f);

        DestroyCar(carA);
    }

    // ---------- 4. Жалобы на надёжность ----------

    [Test] public void Complaints_TwoComplaints_NoPenalty()
    {
        InjectTexts(CarA, (2, ComplaintText), (1, ComplaintText));
        Assert.AreEqual(1f, _manager.GetComplaintModifier(CarA), 0.001f);
    }

    [Test] public void Complaints_ThreeComplaints_Penalty()
    {
        InjectTexts(CarA, (2, ComplaintText), (1, ComplaintText), (1, ComplaintText));
        Assert.AreEqual(0.85f, _manager.GetComplaintModifier(CarA), 0.001f);
    }

    [Test] public void Complaints_TextWithoutMarkers_NotCounted()
    {
        InjectTexts(CarA, (2, "Дорого и сыро."), (1, "Разочарован."), (2, "Не советую."));
        Assert.AreEqual(1f, _manager.GetComplaintModifier(CarA), 0.001f,
            "Жалобы без маркеров надёжности не должны влиять на спрос");
    }

    [Test] public void Complaints_PositiveReviews_NeverCount()
    {
        InjectTexts(CarA, (5, ComplaintText), (5, ComplaintText), (5, ComplaintText));
        Assert.AreEqual(1f, _manager.GetComplaintModifier(CarA), 0.001f);
    }

    [Test] public void Complaints_ClearedAfterUpgrade_RestoresDemand()
    {
        InjectTexts(CarA, (1, ComplaintText), (1, ComplaintText), (1, ComplaintText));
        Assert.AreEqual(0.85f, _manager.GetComplaintModifier(CarA), 0.001f);

        // Симуляция апгрейда двигателя/платформы
        _manager.ClearReliabilityComplaints(CarA);
        Assert.AreEqual(1f, _manager.GetComplaintModifier(CarA), 0.001f,
            "После починки спрос должен восстановиться");
    }

    // ---------- 5. Интеграция ----------

    [Test] public void DemandModifier_CombinesRatingAndComplaints()
    {
        InjectTexts(CarA,
            (1, ComplaintText), (1, ComplaintText), (1, ComplaintText), (1, "Деньги на ветер."));
        // tier 0.70 × жалобы 0.85 = 0.595
        var car = MakeCar(CarA);
        Assert.AreEqual(0.595f, _manager.GetReviewDemandModifier(car), 0.001f);
        DestroyCar(car);
    }

    [Test] public void DemandModifier_GoodwillStacksOnHighRating()
    {
        InjectRatings(CarA, 5, 5, 5, 5);
        _manager.RespondToReview(CarA, 0, 0); // goodwill +4%
        var car = MakeCar(CarA);
        Assert.AreEqual(1.15f * 1.04f, _manager.GetReviewDemandModifier(car), 0.001f);
        DestroyCar(car);
    }
}
