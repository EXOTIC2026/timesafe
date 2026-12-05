namespace TimeSafe.Core;

public static class Schedule
{
    /// <summary>Prochaine date mensuelle strictement après "now". Jour limité à 1..28 pour éviter les mois courts.</summary>
    public static DateTime NextMonthly(DateTime nowLocal, int dayOfMonth, int hour)
    {
        dayOfMonth = Math.Clamp(dayOfMonth, 1, 28);
        hour = Math.Clamp(hour, 0, 23);
        var candidate = new DateTime(nowLocal.Year, nowLocal.Month, dayOfMonth, hour, 0, 0, nowLocal.Kind);
        return candidate > nowLocal ? candidate : candidate.AddMonths(1);
    }
}
