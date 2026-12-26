using KG.MES.Server.Services.Interfaces;
using KG.MES.Shared.Models.Dto.Glazing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KG.MES.Server.Controllers;

[ApiController]
[Route("api/glazing")]
[Authorize]
public partial class GlazingController : ControllerBase
{
	/// <summary>
	/// Проверить стеклопакет по формуле + габаритам.
	/// </summary>
	[HttpPost("validate")]
	public Task<IActionResult> Validate([FromBody] ValidateRequest request, CancellationToken ct) => ValidateHandler(request, ct);

	/// <summary>
	/// Рекомендовать минимальные формулы по габаритам.
	/// </summary>
	[HttpPost("recommend")]
	public Task<IActionResult> Recommend([FromBody] RecommendRequest request, CancellationToken ct) => RecommendHandler(request, ct);

	/// <summary>
	/// Максимальные габариты стеклопакета по формуле.
	/// </summary>
	[HttpPost("max-dimensions")]
	public Task<IActionResult> MaxDimensions([FromBody] MaxDimensionsRequest request, CancellationToken ct) => MaxDimensionsHandler(request, ct);

	/// <summary>
	/// Минимальные толщины стекол и рамки по размерам.
	/// </summary>
	[HttpPost("min-specs")]
	public Task<IActionResult> MinSpecs([FromBody] MinSpecsRequest request, CancellationToken ct) => MinSpecsHandler(request, ct);
}