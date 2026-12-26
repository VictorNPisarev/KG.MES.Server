using System.Net.Http.Json;
using System.Text.Json;
using KG.MES.Server.Services.Interfaces;
using KG.MES.Shared.Models.Dto.Glazing;

namespace KG.MES.Server.Services;

public class GlazingApiClient : IGlazingApiClient
{
	private readonly HttpClient httpClient;
	private readonly ILogger<GlazingApiClient> logger;

	private static readonly JsonSerializerOptions jsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public GlazingApiClient(HttpClient httpClient, ILogger<GlazingApiClient> logger)
	{
		this.httpClient = httpClient;
		this.logger = logger;
	}

	public async Task<ValidateResponse?> ValidateAsync(ValidateRequest request, CancellationToken ct = default)
	{
		try
		{
			var response = await httpClient.PostAsJsonAsync("api/v1/glazing/validate", request, ct);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync(ct);
				logger.LogWarning("Glazing validate failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<ValidateResponse>(jsonOptions, ct);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error calling glazing validate API");
			return null;
		}
	}

	public async Task<RecommendResponse?> RecommendAsync(RecommendRequest request, CancellationToken ct = default)
	{
		try
		{
			var response = await httpClient.PostAsJsonAsync("api/v1/glazing/recommend", request, ct);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync(ct);
				logger.LogWarning("Glazing recommend failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<RecommendResponse>(jsonOptions, ct);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error calling glazing recommend API");
			return null;
		}
	}

	public async Task<MaxDimensionsResponse?> GetMaxDimensionsAsync(MaxDimensionsRequest request, CancellationToken ct = default)
	{
		try
		{
			var response = await httpClient.PostAsJsonAsync("api/v1/glazing/max-dimensions", request, ct);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync(ct);
				logger.LogWarning("Glazing max-dimensions failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<MaxDimensionsResponse>(jsonOptions, ct);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error calling glazing max-dimensions API");
			return null;
		}
	}

	public async Task<MinSpecsResponse?> GetMinSpecsAsync(MinSpecsRequest request, CancellationToken ct = default)
	{
		try
		{
			var response = await httpClient.PostAsJsonAsync("api/v1/glazing/min-specs", request, ct);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync(ct);
				logger.LogWarning("Glazing min-specs failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<MinSpecsResponse>(jsonOptions, ct);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error calling glazing min-specs API");
			return null;
		}
	}
}