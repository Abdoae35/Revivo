using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Revivo.Api.Authentication;
using Revivo.Api.Vehicles;
using Revivo.Application.Authentication;
using Revivo.Application.Vehicles;

namespace Revivo.Api.Tests;

public sealed class VehicleImageUploadTests : IDisposable
{
    private const string TestSigningKey = "test-only-signing-key-with-32-bytes-minimum";
    private readonly string _tempContentRoot;
    private readonly JwtTokenService _tokens = new("test-issuer", "test-audience", TestSigningKey, 10);

    public VehicleImageUploadTests()
    {
        _tempContentRoot = Path.Combine(Path.GetTempPath(), $"revivo-upload-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempContentRoot);
    }

    [Fact]
    public async Task UploadImageWithoutTokenReturns401()
    {
        await using var app = await StartTestAppAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var content = BuildMultipartFile("car.jpg", [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10]);

        var response = await client.PostAsync("/api/vehicles/upload-image", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UploadImageRejectsEmptyOversizedAndInvalidFilesWithFileErrorKey()
    {
        await using var app = await StartTestAppAsync();
        using var client = CreateAuthorizedClient(app, Guid.NewGuid());

        // 1. Empty file (0 bytes)
        using (var emptyContent = BuildMultipartFile("empty.jpg", []))
        {
            var emptyResponse = await client.PostAsync("/api/vehicles/upload-image", emptyContent);
            await AssertFileValidationProblemAsync(emptyResponse);
        }

        // 2. Oversized file (> 5 MB)
        var oversizedBytes = new byte[(5 * 1024 * 1024) + 1];
        oversizedBytes[0] = 0xFF;
        oversizedBytes[1] = 0xD8;
        oversizedBytes[2] = 0xFF;
        using (var oversizedContent = BuildMultipartFile("huge.jpg", oversizedBytes))
        {
            var oversizedResponse = await client.PostAsync("/api/vehicles/upload-image", oversizedContent);
            await AssertFileValidationProblemAsync(oversizedResponse);
        }

        // 3. Disallowed extension (.svg)
        using (var svgContent = BuildMultipartFile("car.svg", Encoding.UTF8.GetBytes("<svg></svg>")))
        {
            var svgResponse = await client.PostAsync("/api/vehicles/upload-image", svgContent);
            await AssertFileValidationProblemAsync(svgResponse);
        }

        // 4. Mismatched magic bytes (.jpg extension with plain text bytes)
        using (var fakeJpgContent = BuildMultipartFile("fake.jpg", Encoding.UTF8.GetBytes("not-a-jpeg-image")))
        {
            var fakeJpgResponse = await client.PostAsync("/api/vehicles/upload-image", fakeJpgContent);
            await AssertFileValidationProblemAsync(fakeJpgResponse);
        }

        // 5. Mismatched magic bytes (.png extension with JPEG header)
        using (var mismatchedPng = BuildMultipartFile("wrong.png", [0xFF, 0xD8, 0xFF, 0xE0, 0x01, 0x02]))
        {
            var mismatchedResponse = await client.PostAsync("/api/vehicles/upload-image", mismatchedPng);
            await AssertFileValidationProblemAsync(mismatchedResponse);
        }
    }

    [Theory]
    [InlineData("my-car.JPG", ".jpg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x11, 0x22, 0x33, 0x44 })]
    [InlineData("photo.PNG", ".png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x55 })]
    [InlineData("car.webp", ".webp", new byte[] { 0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50, 0x99 })]
    public async Task UploadValidImageSavesUnderOwnerFolderAndServesPublicStaticFile(
        string fileName, string expectedExt, byte[] imageBytes)
    {
        var ownerId = Guid.NewGuid();
        await using var app = await StartTestAppAsync();
        using var authedClient = CreateAuthorizedClient(app, ownerId);
        using var publicClient = new HttpClient();

        using var uploadContent = BuildMultipartFile(fileName, imageBytes);
        var uploadResponse = await authedClient.PostAsync("/api/vehicles/upload-image", uploadContent);

        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);

        using var doc = JsonDocument.Parse(await uploadResponse.Content.ReadAsStringAsync());
        var imageUrl = doc.RootElement.GetProperty("imageUrl").GetString();
        Assert.NotNull(imageUrl);

        var uri = new Uri(imageUrl);
        Assert.StartsWith($"/uploads/vehicles/{ownerId:D}/", uri.AbsolutePath);
        Assert.EndsWith(expectedExt, uri.AbsolutePath);

        // Public static GET on the exact returned URL (no Bearer token, matching Flutter Image.network)
        var staticResponse = await publicClient.GetAsync(imageUrl);
        Assert.Equal(HttpStatusCode.OK, staticResponse.StatusCode);
        var downloadedBytes = await staticResponse.Content.ReadAsByteArrayAsync();
        Assert.Equal(imageBytes, downloadedBytes);
    }

    private static MultipartFormDataContent BuildMultipartFile(string fileName, byte[] bytes)
    {
        var multipart = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        multipart.Add(fileContent, "file", fileName);
        return multipart;
    }

    private static async Task AssertFileValidationProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("file", out var fileErrors));
        Assert.True(fileErrors.GetArrayLength() > 0);
    }

    private HttpClient CreateAuthorizedClient(WebApplication app, Guid ownerId)
    {
        var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var jwt = _tokens.CreateToken(new AuthenticatedUser(ownerId, "owner@example.invalid"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        return client;
    }

    private async Task<WebApplication> StartTestAppAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = _tempContentRoot
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        var webRootPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
        Directory.CreateDirectory(webRootPath);
        builder.Environment.WebRootPath = webRootPath;
        builder.Environment.WebRootFileProvider = new PhysicalFileProvider(webRootPath);

        builder.Services.AddSingleton(_tokens);
        builder.Services.AddScoped<IVehicleService, NoOpVehicleService>();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = _tokens.CreateValidationParameters();
        });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapVehicleEndpoints();

        await app.StartAsync();
        return app;
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempContentRoot))
            Directory.Delete(_tempContentRoot, recursive: true);
    }

    private sealed class NoOpVehicleService : IVehicleService
    {
        public Task<VehicleWriteResult> CreateAsync(Guid ownerId, VehicleInput input, CancellationToken cancellationToken) =>
            Task.FromResult(new VehicleWriteResult(VehicleWriteStatus.NotFound));
        public Task<IReadOnlyList<VehicleDto>> GetAllAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<VehicleDto>>([]);
        public Task<VehicleDto?> GetAsync(Guid ownerId, int id, CancellationToken cancellationToken) =>
            Task.FromResult<VehicleDto?>(null);
        public Task<VehicleWriteResult> UpdateAsync(Guid ownerId, int id, VehicleInput input, CancellationToken cancellationToken) =>
            Task.FromResult(new VehicleWriteResult(VehicleWriteStatus.NotFound));
        public Task<VehicleDeleteStatus> DeleteAsync(Guid ownerId, int id, CancellationToken cancellationToken) =>
            Task.FromResult(VehicleDeleteStatus.NotFound);
    }
}
