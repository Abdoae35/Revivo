using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Revivo.Api.Vehicles;
using Revivo.Application.Vehicles;
using Revivo.Infrastructure;
using Revivo.Infrastructure.Images;

namespace Revivo.Api.Tests;

public class WikipediaCarImageTests
{
    private const string EmptyQueryJson = """{"query":{"pages":{}}}""";

    private const string CommonsExactYearJson = """
        {
          "query": {
            "pages": {
              "100": {
                "pageid": 100,
                "title": "File:2020 Toyota Corolla interior.jpg",
                "index": 1,
                "imageinfo": [{
                  "thumburl": "https://upload.wikimedia.org/wikipedia/commons/thumb/a/a1/2020_Toyota_Corolla_interior.jpg/960px-2020_Toyota_Corolla_interior.jpg",
                  "thumbwidth": 960,
                  "thumbheight": 640,
                  "descriptionurl": "https://commons.wikimedia.org/wiki/File:2020_Toyota_Corolla_interior.jpg"
                }]
              },
              "101": {
                "pageid": 101,
                "title": "File:2020 Toyota Corolla sedan.jpg",
                "index": 2,
                "imageinfo": [{
                  "thumburl": "https://upload.wikimedia.org/wikipedia/commons/thumb/b/b2/2020_Toyota_Corolla_sedan.jpg/960px-2020_Toyota_Corolla_sedan.jpg",
                  "thumbwidth": 960,
                  "thumbheight": 600,
                  "descriptionurl": "https://commons.wikimedia.org/wiki/File:2020_Toyota_Corolla_sedan.jpg",
                  "extmetadata": {
                    "Artist": { "value": "<a href=\"https://commons.wikimedia.org/wiki/User:AutoFan\">AutoFan</a>" }
                  }
                }]
              }
            }
          }
        }
        """;

    private const string WikipediaGenerationJson = """
        {
          "query": {
            "pages": {
              "200": {
                "pageid": 200,
                "title": "List of Toyota Corolla models",
                "index": 1,
                "fullurl": "https://en.wikipedia.org/wiki/List_of_Toyota_Corolla_models",
                "thumbnail": {
                  "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/1/11/Corolla_list.jpg/960px-Corolla_list.jpg",
                  "width": 960,
                  "height": 540
                }
              },
              "201": {
                "pageid": 201,
                "title": "Toyota Corolla (E210)",
                "index": 2,
                "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla_(E210)",
                "thumbnail": {
                  "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/2/22/Toyota_Corolla_E210.jpg/960px-Toyota_Corolla_E210.jpg",
                  "width": 960,
                  "height": 540
                }
              }
            }
          }
        }
        """;

    private const string CanonicalRedirectJson = """
        {
          "query": {
            "redirects": [{"from": "Chevrolet Optra", "to": "Daewoo Lacetti"}],
            "pages": {
              "300": {
                "pageid": 300,
                "title": "Daewoo Lacetti",
                "fullurl": "https://en.wikipedia.org/wiki/Daewoo_Lacetti",
                "thumbnail": {
                  "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/3/33/Daewoo_Lacetti.jpg/960px-Daewoo_Lacetti.jpg",
                  "width": 960,
                  "height": 640
                }
              }
            }
          }
        }
        """;

    private const string AutomobileFallbackJson = """
        {
          "query": {
            "pages": {
              "400": {
                "pageid": 400,
                "title": "Toyota Corolla",
                "index": 1,
                "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                "thumbnail": {
                  "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/4/44/Toyota_Corolla_main.jpg/960px-Toyota_Corolla_main.jpg",
                  "width": 960,
                  "height": 600
                }
              }
            }
          }
        }
        """;

    [Fact]
    public async Task Tier1CommonsExactYearMatchReturnsExactVehicleAndCaches()
    {
        var handler = new StubHandler(req =>
            req.RequestUri!.Host.Contains("commons.wikimedia.org")
                ? JsonOk(CommonsExactYearJson)
                : JsonOk(EmptyQueryJson));
        var service = CreateService(handler);

        var first = await service.GetImageAsync(7, 2020, CancellationToken.None);
        var second = await service.GetImageAsync(7, 2020, CancellationToken.None);

        Assert.Equal(CarImageStatus.Found, first.Status);
        Assert.Same(first, second);
        Assert.Equal(1, handler.Calls);
        Assert.True(first.IsExactVehicle);
        Assert.Null(first.UnsplashUrl);
        Assert.Equal("https://upload.wikimedia.org/wikipedia/commons/thumb/b/b2/2020_Toyota_Corolla_sedan.jpg/960px-2020_Toyota_Corolla_sedan.jpg", first.ImageUrl);
        Assert.Equal("Wikimedia Commons · AutoFan", first.PhotographerName);
        Assert.Equal("https://commons.wikimedia.org/wiki/File:2020_Toyota_Corolla_sedan.jpg", first.PhotographerUrl);
        Assert.Equal("https://commons.wikimedia.org/wiki/File:2020_Toyota_Corolla_sedan.jpg", first.PhotoUrl);
    }

    [Fact]
    public async Task Tier1WikipediaGenerationMatchUsedWhenCommonsHasNoMatch()
    {
        var handler = new StubHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("commons.wikimedia.org")) return JsonOk(EmptyQueryJson);
            if (url.Contains("generator=search") && url.Contains("2020")) return JsonOk(WikipediaGenerationJson);
            return JsonOk(EmptyQueryJson);
        });
        var service = CreateService(handler);

        var result = await service.GetImageAsync(7, 2020, CancellationToken.None);

        Assert.Equal(CarImageStatus.Found, result.Status);
        Assert.False(result.IsExactVehicle);
        Assert.Null(result.UnsplashUrl);
        Assert.Equal("Wikipedia · Toyota Corolla (E210)", result.PhotographerName);
        Assert.Equal("https://en.wikipedia.org/wiki/Toyota_Corolla_(E210)", result.PhotoUrl);
        Assert.Equal("https://upload.wikimedia.org/wikipedia/commons/thumb/2/22/Toyota_Corolla_E210.jpg/960px-Toyota_Corolla_E210.jpg", result.ImageUrl);
    }

    [Fact]
    public async Task Tier2CanonicalRedirectFallbackReturnsRedirectedModelImage()
    {
        var handler = new StubHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("redirects=1") && url.Contains("titles=")) return JsonOk(CanonicalRedirectJson);
            return JsonOk(EmptyQueryJson);
        });
        var service = CreateService(handler);

        var result = await service.GetImageAsync(8, 2008, CancellationToken.None);

        Assert.Equal(CarImageStatus.Found, result.Status);
        Assert.False(result.IsExactVehicle);
        Assert.Null(result.UnsplashUrl);
        Assert.Equal("Wikipedia · Daewoo Lacetti", result.PhotographerName);
        Assert.Equal("https://en.wikipedia.org/wiki/Daewoo_Lacetti", result.PhotographerUrl);
        Assert.Equal("https://en.wikipedia.org/wiki/Daewoo_Lacetti", result.PhotoUrl);
        Assert.Equal("https://upload.wikimedia.org/wikipedia/commons/thumb/3/33/Daewoo_Lacetti.jpg/960px-Daewoo_Lacetti.jpg", result.ImageUrl);
    }

    [Fact]
    public async Task Tier2AutomobileSearchFallbackReturnsModelImageWhenCanonicalMissing()
    {
        var handler = new StubHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("automobile")) return JsonOk(AutomobileFallbackJson);
            return JsonOk(EmptyQueryJson);
        });
        var service = CreateService(handler);

        var result = await service.GetImageAsync(7, 2020, CancellationToken.None);

        Assert.Equal(CarImageStatus.Found, result.Status);
        Assert.False(result.IsExactVehicle);
        Assert.Null(result.UnsplashUrl);
        Assert.Equal("Wikipedia · Toyota Corolla", result.PhotographerName);
    }

    [Fact]
    public async Task AcceptsThumbWikimediaOrgUrlWithQueryParameters()
    {
        const string thumbHostJson = """
            {
              "query": {
                "pages": {
                  "498": {
                    "pageid": 498,
                    "title": "Toyota Corolla",
                    "index": 1,
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "https://thumb.wikimedia.org/wikipedia/commons/thumb/1/10/Car.svg/960px-Car.svg.png?utm_source=en.wikipedia.org",
                      "width": 960,
                      "height": 600
                    }
                  },
                  "499": {
                    "pageid": 499,
                    "title": "Toyota Corolla",
                    "index": 2,
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "https://thumb.wikimedia.org/wikipedia/commons/1/10/Car.svg?utm_source=en.wikipedia.org",
                      "width": 960,
                      "height": 600
                    }
                  },
                  "500": {
                    "pageid": 500,
                    "title": "Toyota Corolla",
                    "index": 3,
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "https://thumb.wikimedia.org/wikipedia/commons/thumb/4/44/Toyota_Corolla_sedan.jpg/960px-Toyota_Corolla_sedan.jpg?utm_source=en.wikipedia.org",
                      "width": 960,
                      "height": 600
                    }
                  }
                }
              }
            }
            """;

        var handler = new StubHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("redirects=1") && url.Contains("titles=")) return JsonOk(thumbHostJson);
            return JsonOk(EmptyQueryJson);
        });
        var service = CreateService(handler);

        var result = await service.GetImageAsync(7, 2020, CancellationToken.None);

        Assert.Equal(CarImageStatus.Found, result.Status);
        Assert.Equal(
            "https://thumb.wikimedia.org/wikipedia/commons/thumb/4/44/Toyota_Corolla_sedan.jpg/960px-Toyota_Corolla_sedan.jpg?utm_source=en.wikipedia.org",
            result.ImageUrl);
    }

    [Fact]
    public async Task RejectsSvgLogosIconsHttpAndNarrowImages()
    {
        const string rejectedJson = """
            {
              "query": {
                "pages": {
                  "1": {
                    "title": "Toyota Corolla",
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/1/10/Toyota_logo.svg/960px-Toyota_logo.svg.png",
                      "width": 960, "height": 500
                    }
                  },
                  "2": {
                    "title": "Toyota Corolla",
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "http://upload.wikimedia.org/wikipedia/commons/thumb/1/10/Corolla.jpg/960px-Corolla.jpg",
                      "width": 960, "height": 500
                    }
                  },
                  "3": {
                    "title": "Toyota Corolla",
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/1/10/Corolla_small.jpg/320px-Corolla_small.jpg",
                      "width": 320, "height": 200
                    }
                  },
                  "4": {
                    "title": "Toyota Corolla",
                    "fullurl": "https://en.wikipedia.org/wiki/Toyota_Corolla",
                    "thumbnail": {
                      "source": "https://upload.wikimedia.org/wikipedia/commons/thumb/1/10/Corolla_badge_icon.png/960px-Corolla_badge_icon.png",
                      "width": 960, "height": 500
                    }
                  }
                }
              }
            }
            """;

        var handler = new StubHandler(_ => JsonOk(rejectedJson));
        var service = CreateService(handler);

        var first = await service.GetImageAsync(7, 2020, CancellationToken.None);
        var second = await service.GetImageAsync(7, 2020, CancellationToken.None);

        Assert.Equal(CarImageStatus.NoImage, first.Status);
        Assert.Same(first, second);
        Assert.Equal(4, handler.Calls);
    }

    [Fact]
    public async Task RateLimitReturnsRateLimitedAndCaches()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        var service = CreateService(handler);

        var first = await service.GetImageAsync(7, 2020, CancellationToken.None);
        var second = await service.GetImageAsync(7, 2020, CancellationToken.None);

        Assert.Equal(CarImageStatus.RateLimited, first.Status);
        Assert.Same(first, second);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task TimeoutNetworkServerErrorAndMalformedJsonReturnUnavailableWithoutCaching()
    {
        var timedOut = CreateService(new StubHandler(_ => throw new TaskCanceledException()));
        Assert.Equal(CarImageStatus.Unavailable, (await timedOut.GetImageAsync(7, 2020, CancellationToken.None)).Status);

        var networkFailed = CreateService(new StubHandler(_ => throw new HttpRequestException()));
        Assert.Equal(CarImageStatus.Unavailable, (await networkFailed.GetImageAsync(7, 2020, CancellationToken.None)).Status);

        var serverErrorHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var serverError = CreateService(serverErrorHandler);
        Assert.Equal(CarImageStatus.Unavailable, (await serverError.GetImageAsync(7, 2020, CancellationToken.None)).Status);
        var callsAfterFirst = serverErrorHandler.Calls;
        Assert.Equal(CarImageStatus.Unavailable, (await serverError.GetImageAsync(7, 2020, CancellationToken.None)).Status);
        Assert.True(serverErrorHandler.Calls > callsAfterFirst);

        var malformed = CreateService(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent("not-json") }));
        Assert.Equal(CarImageStatus.Unavailable, (await malformed.GetImageAsync(7, 2020, CancellationToken.None)).Status);
    }

    [Fact]
    public async Task InvalidInputsAvoidUpstreamCalls()
    {
        var handler = new StubHandler(_ => JsonOk(EmptyQueryJson));
        var service = CreateService(handler);

        Assert.Equal(CarImageStatus.ModelNotFound, (await service.GetImageAsync(0, 2020, CancellationToken.None)).Status);
        Assert.Equal(CarImageStatus.InvalidYear, (await service.GetImageAsync(7, 1800, CancellationToken.None)).Status);
        Assert.Equal(CarImageStatus.ModelNotFound, (await service.GetImageAsync(99, 2020, CancellationToken.None)).Status);
        Assert.Equal(CarImageStatus.InvalidYear, (await service.GetImageAsync(7, 2000, CancellationToken.None)).Status);
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData(0, 2020, 400)]
    [InlineData(7, 1800, 400)]
    [InlineData(7, 2000, 400)]
    [InlineData(99, 2020, 404)]
    public async Task EndpointMapsInvalidInputs(int modelId, int year, int expectedStatus)
    {
        var method = typeof(CarCatalogEndpoints).GetMethod("GetWikipediaCarImageAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        var service = CreateService(new StubHandler(_ => JsonOk(EmptyQueryJson)));
        var response = await (Task<IResult>)method.Invoke(null, [modelId, year, service, CancellationToken.None])!;
        Assert.Equal(expectedStatus, ((IStatusCodeHttpResult)response).StatusCode);
    }

    [Theory]
    [InlineData(CarImageStatus.Found, true, "found", "Year-matched vehicle photo from Wikimedia.")]
    [InlineData(CarImageStatus.Found, false, "found", "Model-matched vehicle photo from Wikipedia.")]
    [InlineData(CarImageStatus.NoImage, false, "noImage", null)]
    [InlineData(CarImageStatus.RateLimited, false, "rateLimited", null)]
    [InlineData(CarImageStatus.Unavailable, false, "unavailable", null)]
    public async Task EndpointMapsStatusesWithNullUnsplashUrl(
        CarImageStatus status, bool isExactVehicle, string expectedStatus, string? expectedMessage)
    {
        var method = typeof(CarCatalogEndpoints).GetMethod("GetWikipediaCarImageAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        var stubResult = new CarImageResult(
            status,
            status == CarImageStatus.Found ? "https://upload.wikimedia.org/wikipedia/commons/thumb/a/a1/Car.jpg/960px-Car.jpg" : null,
            status == CarImageStatus.Found ? "Wikipedia · Toyota Corolla" : null,
            status == CarImageStatus.Found ? "https://en.wikipedia.org/wiki/Toyota_Corolla" : null,
            status == CarImageStatus.Found ? "https://en.wikipedia.org/wiki/Toyota_Corolla" : null,
            UnsplashUrl: null,
            IsExactVehicle: isExactVehicle);

        var response = await (Task<IResult>)method.Invoke(null, [7, 2020, new StubWikipediaImages(stubResult), CancellationToken.None])!;
        Assert.Equal(200, ((IStatusCodeHttpResult)response).StatusCode);

        var body = Assert.IsType<CarImageResponse>(((IValueHttpResult)response).Value);
        Assert.Equal(expectedStatus, body.Status);
        Assert.Null(body.UnsplashUrl);
        Assert.Equal(isExactVehicle, body.IsExactVehicle);
        Assert.NotEmpty(body.Message);
        if (expectedMessage is not null) Assert.Equal(expectedMessage, body.Message);
    }

    [Fact]
    public void DependencyInjectionRegistersWikimediaClientsWithUserAgent()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:RevivoDb"] = "Server=localhost;Database=RevivoTest;Trusted_Connection=True;"
        }).Build();

        services.AddInfrastructure(config);
        using var provider = services.BuildServiceProvider();

        var factory = provider.GetRequiredService<IHttpClientFactory>();
        var wikiClient = factory.CreateClient("Wikipedia");
        var commonsClient = factory.CreateClient("WikimediaCommons");

        Assert.Equal(new Uri("https://en.wikipedia.org/"), wikiClient.BaseAddress);
        Assert.Equal(new Uri("https://commons.wikimedia.org/"), commonsClient.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(5), wikiClient.Timeout);
        Assert.Equal(TimeSpan.FromSeconds(5), commonsClient.Timeout);
        Assert.Contains("RevivoApi/1.0", wikiClient.DefaultRequestHeaders.UserAgent.ToString());
        Assert.Contains("RevivoApi/1.0", commonsClient.DefaultRequestHeaders.UserAgent.ToString());
    }

    private static HttpResponseMessage JsonOk(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json) };

    private static WikipediaCarImageService CreateService(StubHandler handler)
    {
        return new WikipediaCarImageService(
            new StubCatalog(),
            new StubFactory(handler),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<WikipediaCarImageService>.Instance);
    }

    private sealed class StubCatalog : ICarCatalogService
    {
        public Task<CarImageModelDto?> GetModelForImageAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult<CarImageModelDto?>(id switch
            {
                7 => new("Toyota", "Corolla", 2010, 2025),
                8 => new("Chevrolet", "Optra", 2004, 2013),
                _ => null
            });

        public Task<IReadOnlyList<CarMakeDto>> GetMakesAsync(string? search, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CarMakeDto>>([]);
        public Task<IReadOnlyList<CarModelDto>> GetModelsAsync(int makeId, string? search, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CarModelDto>>([]);
        public Task<IReadOnlyList<int>> GetYearsAsync(int modelId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<int>>([]);
    }

    private sealed class StubFactory(StubHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false)
        {
            BaseAddress = name == "WikimediaCommons"
                ? new Uri("https://commons.wikimedia.org/")
                : new Uri("https://en.wikipedia.org/")
        };
    }

    private sealed class StubWikipediaImages(CarImageResult result) : IWikipediaCarImageService
    {
        public Task<CarImageResult> GetImageAsync(int modelId, int year, CancellationToken cancellationToken) =>
            Task.FromResult(result);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(respond(request));
        }
    }
}
