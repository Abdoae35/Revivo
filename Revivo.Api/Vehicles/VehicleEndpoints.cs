using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Revivo.Application.Vehicles;

namespace Revivo.Api.Vehicles;

public static class VehicleEndpoints
{
    private const long MaxImageBytes = 5 * 1024 * 1024;

    public static IEndpointRouteBuilder MapVehicleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/vehicles").RequireAuthorization();
        group.MapPost("", CreateAsync);
        group.MapPost("/upload-image", UploadImageAsync).DisableAntiforgery();
        group.MapGet("", GetAllAsync);
        group.MapGet("/{id:int}", GetAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", DeleteAsync);
        return endpoints;
    }

    private static async Task<IResult> UploadImageAsync(
        IFormFile? file,
        HttpContext httpContext,
        ClaimsPrincipal principal,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        if (!TryOwner(principal, out var ownerId)) return Results.Unauthorized();

        if (file is null || file.Length == 0)
            return FileValidationError("An image file is required.");
        if (file.Length > MaxImageBytes)
            return FileValidationError("Image file size cannot exceed 5 MB.");

        var normalizedExtension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (normalizedExtension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return FileValidationError("Only .jpg, .jpeg, .png, and .webp images are allowed.");

        await using var inputStream = file.OpenReadStream();
        var header = new byte[12];
        var headerBytesRead = 0;
        while (headerBytesRead < header.Length)
        {
            var read = await inputStream.ReadAsync(
                header.AsMemory(headerBytesRead, header.Length - headerBytesRead),
                cancellationToken);
            if (read == 0) break;
            headerBytesRead += read;
        }

        if (!HasValidMagicBytes(normalizedExtension, header.AsSpan(0, headerBytesRead)))
            return FileValidationError("Uploaded file content is not a valid JPEG, PNG, or WebP image.");

        var userDirectory = Path.Combine(
            environment.ContentRootPath, "wwwroot", "uploads", "vehicles", ownerId.ToString("D"));
        Directory.CreateDirectory(userDirectory);

        var fileName = $"{Guid.NewGuid():N}{normalizedExtension}";
        var filePath = Path.Combine(userDirectory, fileName);

        await using (var outputStream = new FileStream(
            filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await outputStream.WriteAsync(header.AsMemory(0, headerBytesRead), cancellationToken);
            await inputStream.CopyToAsync(outputStream, cancellationToken);
        }

        var imageUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/uploads/vehicles/{ownerId:D}/{fileName}";
        return Results.Ok(new VehicleImageUploadResponse(imageUrl));
    }

    private static IResult FileValidationError(string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [message] });

    private static bool HasValidMagicBytes(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".jpg" or ".jpeg" => header.Length >= 3 &&
                             header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".png" => header.Length >= 4 &&
                  header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
        ".webp" => header.Length >= 12 &&
                   header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                   header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
        _ => false
    };

    private static async Task<IResult> CreateAsync(VehicleInput input, ClaimsPrincipal principal,
        IVehicleService vehicles, CancellationToken cancellationToken)
    {
        if (!TryOwner(principal, out var ownerId)) return Results.Unauthorized();
        var errors = Validate(input);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var result = await vehicles.CreateAsync(ownerId, input, cancellationToken);
        if (result.Status == VehicleWriteStatus.InvalidModel)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["CarModelId"] = ["Car model does not exist."] });
        return Results.Created($"/api/vehicles/{result.Vehicle!.Id}", result.Vehicle);
    }

    private static async Task<IResult> GetAllAsync(ClaimsPrincipal principal, IVehicleService vehicles, CancellationToken cancellationToken) =>
        TryOwner(principal, out var ownerId) ? Results.Ok(await vehicles.GetAllAsync(ownerId, cancellationToken)) : Results.Unauthorized();

    private static async Task<IResult> GetAsync(int id, ClaimsPrincipal principal, IVehicleService vehicles, CancellationToken cancellationToken)
    {
        if (!TryOwner(principal, out var ownerId)) return Results.Unauthorized();
        var vehicle = await vehicles.GetAsync(ownerId, id, cancellationToken);
        return vehicle is null ? Results.NotFound() : Results.Ok(vehicle);
    }

    private static async Task<IResult> UpdateAsync(int id, VehicleInput input, ClaimsPrincipal principal,
        IVehicleService vehicles, CancellationToken cancellationToken)
    {
        if (!TryOwner(principal, out var ownerId)) return Results.Unauthorized();
        var errors = Validate(input);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var result = await vehicles.UpdateAsync(ownerId, id, input, cancellationToken);
        return result.Status switch
        {
            VehicleWriteStatus.NotFound => Results.NotFound(),
            VehicleWriteStatus.InvalidModel => Results.ValidationProblem(new Dictionary<string, string[]> { ["CarModelId"] = ["Car model does not exist."] }),
            VehicleWriteStatus.MileageBelowMaintenance => Results.ValidationProblem(new Dictionary<string, string[]> { ["CurrentMileageKm"] = ["Mileage cannot be below recorded maintenance mileage."] }),
            _ => Results.Ok(result.Vehicle)
        };
    }

    private static async Task<IResult> DeleteAsync(int id, ClaimsPrincipal principal, IVehicleService vehicles, CancellationToken cancellationToken)
    {
        if (!TryOwner(principal, out var ownerId)) return Results.Unauthorized();
        return await vehicles.DeleteAsync(ownerId, id, cancellationToken) switch
        {
            VehicleDeleteStatus.Deleted => Results.NoContent(),
            VehicleDeleteStatus.HasMaintenance => Results.Conflict(new { message = "Delete maintenance records before deleting this vehicle." }),
            _ => Results.NotFound()
        };
    }

    private static bool TryOwner(ClaimsPrincipal principal, out Guid ownerId) =>
        Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out ownerId) && ownerId != Guid.Empty;

    private static Dictionary<string, string[]> Validate(VehicleInput input)
    {
        var errors = new Dictionary<string, string[]>();
        if (input.CarModelId <= 0) errors["CarModelId"] = ["A car model is required."];
        if (input.Year < 1886 || input.Year > DateTime.UtcNow.Year + 1)
            errors["Year"] = ["Vehicle year is outside the valid range."];
        if (input.CurrentMileageKm < 0) errors["CurrentMileageKm"] = ["Mileage cannot be negative."];
        if (input.Nickname?.Length > 100) errors["Nickname"] = ["Nickname cannot exceed 100 characters."];
        if (input.ImageUrl?.Length > 2048) errors["ImageUrl"] = ["Image URL cannot exceed 2048 characters."];
        return errors;
    }
}
