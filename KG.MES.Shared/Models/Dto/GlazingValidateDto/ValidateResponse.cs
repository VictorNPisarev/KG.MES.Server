using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ValidateResponse
{
	[JsonPropertyName("metrics")]
	public GlazingMetricsDto Metrics { get; set; } = null!;

	[JsonPropertyName("gost")]
	public ProfileValidationResultDto Gost { get; set; } = null!;

	[JsonPropertyName("suppliers")]
	public List<ProfileValidationResultDto> Suppliers { get; set; } = [];
}
