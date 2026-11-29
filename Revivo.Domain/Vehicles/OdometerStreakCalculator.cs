namespace Revivo.Domain.Vehicles;

public sealed record OdometerStreakPoint(int Id, int MileageKm, int? PreviousMileageKm, DateTimeOffset RecordedAt);

public sealed record OdometerStreakSummary(
    int VehicleId,
    int CurrentStreakWeeks,
    int LongestStreakWeeks,
    bool CheckedInThisWeek,
    DateOnly CurrentWeekStartDate,
    DateOnly CurrentWeekEndDate,
    DateTimeOffset? LastCheckInAt,
    int? LastDeltaKm);

public static class OdometerStreakCalculator
{
    public static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId)) return TimeZoneInfo.Utc;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static OdometerStreakSummary Calculate(
        int vehicleId,
        IReadOnlyList<OdometerStreakPoint> readings,
        TimeZoneInfo? timeZone = null,
        DateTimeOffset? utcNow = null)
    {
        var tz = timeZone ?? TimeZoneInfo.Utc;
        var now = utcNow ?? DateTimeOffset.UtcNow;

        var todayLocal = ToLocalDate(now, tz);
        var currentWeekStart = GetMondayOfWeek(todayLocal);
        var currentWeekEnd = currentWeekStart.AddDays(6);

        if (readings.Count == 0)
        {
            return new OdometerStreakSummary(
                vehicleId,
                CurrentStreakWeeks: 0,
                LongestStreakWeeks: 0,
                CheckedInThisWeek: false,
                CurrentWeekStartDate: currentWeekStart,
                CurrentWeekEndDate: currentWeekEnd,
                LastCheckInAt: null,
                LastDeltaKm: null);
        }

        var checkedInWeeks = new HashSet<DateOnly>();
        foreach (var reading in readings)
        {
            var localDate = ToLocalDate(reading.RecordedAt, tz);
            checkedInWeeks.Add(GetMondayOfWeek(localDate));
        }

        var checkedInThisWeek = checkedInWeeks.Contains(currentWeekStart);

        var currentStreak = 0;
        DateOnly? streakStart = checkedInThisWeek
            ? currentWeekStart
            : checkedInWeeks.Contains(currentWeekStart.AddDays(-7))
                ? currentWeekStart.AddDays(-7)
                : null;

        if (streakStart is not null)
        {
            var cursor = streakStart.Value;
            while (checkedInWeeks.Contains(cursor))
            {
                currentStreak++;
                cursor = cursor.AddDays(-7);
            }
        }

        var sortedWeeks = checkedInWeeks.OrderBy(w => w).ToArray();
        var longestStreak = 1;
        var currentRun = 1;
        for (var i = 1; i < sortedWeeks.Length; i++)
        {
            if (sortedWeeks[i] == sortedWeeks[i - 1].AddDays(7))
            {
                currentRun++;
                if (currentRun > longestStreak) longestStreak = currentRun;
            }
            else
            {
                currentRun = 1;
            }
        }

        var orderedDesc = readings
            .OrderByDescending(r => r.RecordedAt)
            .ThenByDescending(r => r.Id)
            .ToArray();

        var latest = orderedDesc[0];
        int? lastDeltaKm = latest.PreviousMileageKm.HasValue
            ? latest.MileageKm - latest.PreviousMileageKm.Value
            : orderedDesc.Length > 1
                ? latest.MileageKm - orderedDesc[1].MileageKm
                : null;

        return new OdometerStreakSummary(
            vehicleId,
            CurrentStreakWeeks: currentStreak,
            LongestStreakWeeks: longestStreak,
            CheckedInThisWeek: checkedInThisWeek,
            CurrentWeekStartDate: currentWeekStart,
            CurrentWeekEndDate: currentWeekEnd,
            LastCheckInAt: latest.RecordedAt,
            LastDeltaKm: lastDeltaKm);
    }

    private static DateOnly ToLocalDate(DateTimeOffset timestamp, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timestamp, timeZone).DateTime);

    private static DateOnly GetMondayOfWeek(DateOnly date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-daysSinceMonday);
    }
}
