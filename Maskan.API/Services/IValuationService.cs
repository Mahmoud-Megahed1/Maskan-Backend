using Maskan.API.DTOs.Valuation;

namespace Maskan.API.Services
{
    public interface IValuationService
    {
        Task<ValuationResultDto> PredictAsync(ValuationRequestDto request, CancellationToken cancellationToken = default);
    }
}
