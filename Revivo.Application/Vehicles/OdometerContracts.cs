namespace Revivo.Application.Vehicles;

public sealed record OdometerInput(int MileageKm, string? Source = null);

public sealed record OdometerStreakResponse(
    int VehicleId,
    int CurrentStreakWeeks,
    int LongestStreakWeeks,
    bool CheckedInThisWeek,
    DateOnly CurrentWeekStartDate,
    DateOnly CurrentWeekEndDate,
    DateTimeOffset? LastCheckInAt,
    int? LastDeltaKm);

public sealed record OdometerUpdateDto(
    int ReadingId,
    int VehicleId,
    int PreviousMileageKm,
    int CurrentMileageKm,
    int DeltaKm,
    string Source,
    DateTimeOffset RecordedAt,
    OdometerStreakResponse Streak);

public sealed record OdometerReadingDto(
    int Id,
    int VehicleId,
    int MileageKm,
    DateTimeOffset RecordedAt,
    Guid RecordedByUserId,
    int? PreviousMileageKm = null,
    int? DeltaKm = null,
    string Source = "Manual");

public sealed record OdometerHistoryDto(IReadOnlyList<OdometerReadingDto> Items, int Page, int PageSize, int TotalCount);
public enum OdometerWriteStatus { Success, NotFound, LowerMileage }
public sealed record OdometerWriteResult(OdometerWriteStatus Status, OdometerUpdateDto? Update = null);

public interface IOdometerService
{
    Task<OdometerWriteResult> RecordAsync(Guid ownerId, int vehicleId, int mileageKm, string? source, CancellationToken cancellationToken);
    Task<OdometerHistoryDto?> GetHistoryAsync(Guid ownerId, int vehicleId, int page, int pageSize, CancellationToken cancellationToken);
    Task<OdometerStreakResponse?> GetStreakAsync(Guid userId, int vehicleId, CancellationToken cancellationToken);
}
