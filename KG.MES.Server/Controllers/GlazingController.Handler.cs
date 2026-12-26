using KG.MES.Server.Services.Interfaces;
using KG.MES.Shared.Models.Dto.Glazing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KG.MES.Server.Controllers;

public partial class GlazingController
{
	private readonly IGlazingApiClient glazingApiClient;
	private readonly ILogger<GlazingController> logger;

	public GlazingController(IGlazingApiClient glazingApiClient, ILogger<GlazingController> logger)
	{
		this.glazingApiClient = glazingApiClient;
		this.logger = logger;
	}

	public async Task<IActionResult> ValidateHandler(ValidateRequest request, CancellationToken ct)
	{
		if (request == null)
			return BadRequest(new { error = "Request body is required" });

		if (request.WidthMm <= 0 || request.HeightMm <= 0)
			return BadRequest(new { error = "WidthMm and HeightMm must be > 0" });

		if (string.IsNullOrWhiteSpace(request.Formula))
			return BadRequest(new { error = "Formula is required" });

		var result = await glazingApiClient.ValidateAsync(request, ct);

		if (result == null)
		{
			logger.LogWarning("Glazing validate: external API returned null");
			return StatusCode(503, new { error = "Glazing validation service is unavailable" });
		}

		return Ok(result);
	}

	public async Task<IActionResult> RecommendHandler(RecommendRequest request, CancellationToken ct)
	{
		if (request == null)
			return BadRequest(new { error = "Request body is required" });

		if (request.WidthMm <= 0 || request.HeightMm <= 0)
			return BadRequest(new { error = "WidthMm and HeightMm must be > 0" });

		if (request.ChambersCount <= 0)
			return BadRequest(new { error = "ChambersCount must be > 0" });

		var result = await glazingApiClient.RecommendAsync(request, ct);

		if (result == null)
		{
			logger.LogWarning("Glazing recommend: external API returned null");
			return StatusCode(503, new { error = "Glazing recommendation service is unavailable" });
		}

		return Ok(result);
	}

	/// <summary>
	/// Максимальные габариты стеклопакета по формуле.
	/// </summary>
	private async Task<IActionResult> MaxDimensionsHandler(MaxDimensionsRequest request, CancellationToken ct)
	{
		if (request == null)
			return BadRequest(new { error = "Request body is required" });

		if (string.IsNullOrWhiteSpace(request.Formula))
			return BadRequest(new { error = "Formula is required" });

		var result = await glazingApiClient.GetMaxDimensionsAsync(request, ct);

		if (result == null)
		{
			logger.LogWarning("Glazing max-dimensions: external API returned null");
			return StatusCode(503, new { error = "Glazing service is unavailable" });
		}

		return Ok(result);
	}

	/// <summary>
	/// Минимальные толщины стекол и рамки по размерам.
	/// </summary>
	public async Task<IActionResult> MinSpecsHandler(MinSpecsRequest request, CancellationToken ct)
	{
		if (request == null)
			return BadRequest(new { error = "Request body is required" });

		if (request.WidthMm <= 0 || request.HeightMm <= 0)
			return BadRequest(new { error = "WidthMm and HeightMm must be > 0" });

		if (request.ChambersCount <= 0)
			return BadRequest(new { error = "ChambersCount must be > 0" });

		var result = await glazingApiClient.GetMinSpecsAsync(request, ct);

		if (result == null)
		{
			logger.LogWarning("Glazing min-specs: external API returned null");
			return StatusCode(503, new { error = "Glazing service is unavailable" });
		}

		return Ok(result);
	}
}