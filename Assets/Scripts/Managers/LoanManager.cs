using System.Collections.Generic;
using UnityEngine;

public class LoanManager : MonoBehaviour
{
    public static LoanManager Instance { get; private set; }

    [System.Serializable]
    public class Loan
    {
        public float amount;
        public float interestRate;
        public int remainingMonths;
        public float monthlyPayment;
        public int overdueMonths;   // 🆕 накопленная просрочка
    }

    private List<Loan> activeLoans = new List<Loan>();

    /// <summary>Сколько месяцев подряд компания в просрочке —
    /// можно показывать в UI и привязать к понижению кредитного рейтинга.</summary>
    public int TotalOverdueMonths { get; private set; }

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

    public bool TakeLoan(float amount, int months, float interestRate)
    {
        if (amount <= 0f || months <= 0)
        {
            UIManager.Instance?.ShowNotification("Некорректные параметры кредита");
            return false;
        }

        // Аннуитет: r * (1+r)^n / ((1+r)^n - 1). При r=0 — простой платёж.
        float r = interestRate;
        float monthlyPayment = r <= 0f
            ? amount / months
            : amount * r / (1f - Mathf.Pow(1f + r, -months));

        var economy = CarCompanyManager.Instance.EconomyManager;
        economy.AddMoney(amount);

        activeLoans.Add(new Loan
        {
            amount = amount,
            interestRate = interestRate,
            remainingMonths = months,
            monthlyPayment = monthlyPayment
        });

        UIManager.Instance?.ShowNotification(
            $"Кредит на ${amount:F0} взят. Ежемесячный платёж: ${monthlyPayment:F2}");
        return true;
    }

    private void OnMonthChanged()
    {
        var economy = CarCompanyManager.Instance.EconomyManager;

        for (int i = activeLoans.Count - 1; i >= 0; i--)
        {
            var loan = activeLoans[i];

            if (economy.Money < loan.monthlyPayment)
            {
                // Штраф заменяет платёж, но не оставляет кредит вечным:
                // платим 10% от баланса в счёт кредита и уменьшаем срок.
                float penalty = (float)(economy.Money * 0.1f);
                economy.Money -= penalty;

                // Зачёт штрафа в тело кредита: срок удлиняется на то,
                // что не покрыто. Долг реально тает — есть путь из ямы.
                float coveredMonths = penalty / Mathf.Max(loan.monthlyPayment, 0.01f);
                loan.remainingMonths -= Mathf.FloorToInt(coveredMonths);

                loan.overdueMonths++;
                TotalOverdueMonths++;

                if (loan.remainingMonths <= 0)
                {
                    activeLoans.RemoveAt(i);
                    UIManager.Instance?.ShowNotification(
                        "Кредит закрыт досрочно за счёт штрафного платежа");
                }
                else
                {
                    UIManager.Instance?.ShowNotification(
                        $"Недостаточно денег для оплаты кредита! " +
                        $"Штраф ${penalty:F2} зачтён в счёт долга");
                }
                continue;
            }

            economy.Money -= loan.monthlyPayment;
            loan.remainingMonths--;

            if (loan.remainingMonths <= 0)
            {
                activeLoans.RemoveAt(i);
                UIManager.Instance?.ShowNotification("Кредит полностью погашен!");
            }
        }
    }

    public List<Loan> GetActiveLoans() => activeLoans;

    public void FillSaveData(SaveData data) => data.loans = activeLoans;
    public void LoadFromSave(SaveData data) => activeLoans = data.loans ?? new List<Loan>();
}
