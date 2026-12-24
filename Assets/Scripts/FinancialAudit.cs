/// <summary>
/// Точка аудита финансовых операций для автотестов.
/// Продакшен-логики не содержит: только запись последнего списания
/// и последнего уведомления, чтобы тесты могли сверить цифры.
/// </summary>
public static class FinancialAudit
{
    public static double LastSpend;
    public static bool HasSpend;
    public static string LastNotification = "";

    public static void Reset()
    {
        HasSpend = false;
        LastSpend = 0;
        LastNotification = "";
    }
}
