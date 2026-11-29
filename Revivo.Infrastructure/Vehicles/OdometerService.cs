using Microsoft.EntityFrameworkCore;
using Revivo.Application.Vehicles;
using Revivo.Domain.Entities;
using Revivo.Domain.Vehicles;
using Revivo.Infrastructure.Persistence;

namespace Revivo.Infrastructure.Vehicles;

public sealed class OdometerService(RevivoDbContext db) : IOdometerService
{
    public async Task<OdometerWriteResult> RecordAsync(Guid ownerId, int vehicleId, int mileageKm, string? source,
        CancellationToken cancellationToken)
    {
        if (mileageKm < 0) throw new ArgumentOutOfRangeException(nameof(mileageKm));
        if (!OdometerReading.TryNormalizeSource(source, out var normalizedSource))
            throw new ArgumentException("Source must be Manual, WeeklyCheckIn, or CameraOcr.", nameof(source));

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var vehicle = await db.Vehicles.FirstOrDefaultAsync(
            v => v.Id == vehicleId && v.OwnerId == ownerId, cancellationToken);
        if (vehicle is null) return new(OdometerWriteStatus.NotFound);
        if (mileageKm < vehicle.CurrentMileageKm) return new(OdometerWriteStatus.LowerMileage);

        var previousMileageKm = vehicle.CurrentMileageKm;
        vehicle.CurrentMileageKm = mileageKm;

        var reading = new OdometerReading
        {
            VehicleId = vehicleId,
            MileageKm = mileageKm,
            PreviousMileageKm = previousMileageKm,
            Source = normalizedSource,
            RecordedByUserId = ownerId,
            RecordedAt = DateTimeOffset.UtcNow
        };
        db.OdometerReadings.Add(reading);
        await db.SaveChangesAsync(cancellationToken);

        var streak = await CalculateStreakCoreAsync(vehicleId, ownerId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var deltaKm = mileageKm - previousMileageKm;
        return new(OdometerWriteStatus.Success, new OdometerUpdateDto(
            reading.Id,
            vehicleId,
            previousMileageKm,
            mileageKm,
            deltaKm,
            reading.Source,
            reading.RecordedAt,
            streak));
    }

    public async Task<OdometerHistoryDto?> GetHistoryAsync(Guid ownerId, int vehicleId, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        if (!await VehicleAccess.CanReadAsync(db, ownerId, vehicleId, cancellationToken)) return null;
        var readings = db.OdometerReadings.AsNoTracking().Where(reading => reading.VehicleId == vehicleId);
        var total = await readings.CountAsync(cancellationToken);
        var items = await readings.OrderByDescending(reading => reading.RecordedAt)
            .ThenByDescending(reading => reading.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(reading => new OdometerReadingDto(
                reading.Id,
                reading.VehicleId,
                reading.MileageKm,
                reading.RecordedAt,
                reading.RecordedByUserId,
                reading.PreviousMileageKm,
                reading.PreviousMileageKm.HasValue ? reading.MileageKm - reading.PreviousMileageKm.Value : null,
                reading.Source))
            .ToListAsync(cancellationToken);
        return new(items, page, pageSize, total);
    }

    public async Task<OdometerStreakResponse?> GetStreakAsync(Guid userId, int vehicleId,
        CancellationToken cancellationToken)
    {
        if (!await VehicleAccess.CanReadAsync(db, userId, vehicleId, cancellationToken)) return null;
        var vehicleOwnerId = await db.Vehicles.AsNoTracking()
            .Where(vehicle => vehicle.Id == vehicleId)
            .Select(vehicle => (Guid?)vehicle.OwnerId)
            .FirstOrDefaultAsync(cancellationToken);
        if (vehicleOwnerId is null) return null;

        return await CalculateStreakCoreAsync(vehicleId, vehicleOwnerId.Value, cancellationToken);
    }

    private async Task<OdometerStreakResponse> CalculateStreakCoreAsync(int vehicleId, Guid ownerId,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await db.NotificationSettings.AsNoTracking()
            .Where(settings => settings.VehicleId == vehicleId && settings.UserId == ownerId)
            .Select(settings => settings.TimeZoneId)
            .FirstOrDefaultAsync(cancellationToken);

        var timeZone = OdometerStreakCalculator.ResolveTimeZone(timeZoneId);
        var points = await db.OdometerReadings.AsNoTracking()
            .Where(reading => reading.VehicleId == vehicleId)
            .Select(reading => new OdometerStreakPoint(
                reading.Id,
                reading.MileageKm,
                reading.PreviousMileageKm,
                reading.RecordedAt))
            .ToListAsync(cancellationToken);

        var summary = OdometerStreakCalculator.Calculate(vehicleId, points, timeZone);
        return new OdometerStreakResponse(
            summary.VehicleId,
            summary.CurrentStreakWeeks,
            summary.LongestStreakWeeks,
            summary.CheckedInThisWeek,
            summary.CurrentWeekStartDate,
            summary.CurrentWeekEndDate,
            summary.LastCheckInAt,
            summary.LastDeltaKm);
    }
}
