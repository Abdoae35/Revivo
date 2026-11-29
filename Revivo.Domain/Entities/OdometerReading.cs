namespace Revivo.Domain.Entities;

public sealed class OdometerReading
{
    public const string DefaultSource = "Manual";

    private int _mileageKm;
    private int? _previousMileageKm;
    private string _source = DefaultSource;

    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public int MileageKm
    {
        get => _mileageKm;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Mileage cannot be negative.");
            _mileageKm = value;
        }
    }
    public int? PreviousMileageKm
    {
        get => _previousMileageKm;
        set
        {
            if (value is < 0) throw new ArgumentOutOfRangeException(nameof(value), "Previous mileage cannot be negative.");
            _previousMileageKm = value;
        }
    }
    public string Source
    {
        get => _source;
        set
        {
            if (!TryNormalizeSource(value, out var normalized))
                throw new ArgumentException("Source must be Manual, WeeklyCheckIn, or CameraOcr.", nameof(value));
            _source = normalized;
        }
    }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid RecordedByUserId { get; set; }

    public static bool TryNormalizeSource(string? input, out string normalized)
    {
        if (input is null)
        {
            normalized = DefaultSource;
            return true;
        }

        normalized = input.Trim().ToLowerInvariant() switch
        {
            "manual" => "Manual",
            "weeklycheckin" => "WeeklyCheckIn",
            "cameraocr" => "CameraOcr",
            _ => string.Empty
        };
        return normalized.Length > 0;
    }
}
