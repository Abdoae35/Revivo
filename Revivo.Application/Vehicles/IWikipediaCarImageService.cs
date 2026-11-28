namespace Revivo.Application.Vehicles;

public interface IWikipediaCarImageService
{
    Task<CarImageResult> GetImageAsync(int modelId, int year, CancellationToken cancellationToken);
}
