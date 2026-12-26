using KG.MES.Shared.Models.Dto.Glazing;

namespace KG.MES.Server.Services.Interfaces;

public interface IGlazingApiClient
{
	Task<ValidateResponse?> ValidateAsync(ValidateRequest request, CancellationToken ct = default);
	Task<RecommendResponse?> RecommendAsync(RecommendRequest request, CancellationToken ct = default);
	Task<MaxDimensionsResponse?> GetMaxDimensionsAsync(MaxDimensionsRequest request, CancellationToken ct = default);
	Task<MinSpecsResponse?> GetMinSpecsAsync(MinSpecsRequest request, CancellationToken ct = default);
}