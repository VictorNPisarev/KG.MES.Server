using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ProfileMaxDimensionsDto
{
	[JsonPropertyName("profileCode")]
	public string ProfileCode { get; set; } = string.Empty;

	[JsonPropertyName("profileName")]
	public string ProfileName { get; set; } = string.Empty;

	[JsonPropertyName("isFormulaAllowed")]
	public bool IsFormulaAllowed { get; set; }

	[JsonPropertyName("note")]
	public string? Note { get; set; }

	[JsonPropertyName("maxAreaWarrantyM2")]
	public decimal? MaxAreaWarrantyM2 { get; set; }

	[JsonPropertyName("maxSquareWarranty")]
	public DimensionBoundDto? MaxSquareWarranty { get; set; }          // Квадрат (1:1)

	[JsonPropertyName("maxRectWarrantyRatio")]
	public DimensionBoundDto? MaxRectWarrantyRatio { get; set; }       // Предельное соотношение с гарантией (обычно 3:1)

	[JsonPropertyName("maxRectAbsoluteRatio")]
	public DimensionBoundDto? MaxRectAbsoluteRatio { get; set; }       // Предельное соотношение без гарантии (9:1, 12:1)
}
