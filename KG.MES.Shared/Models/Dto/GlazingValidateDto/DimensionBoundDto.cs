using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class DimensionBoundDto
{
	[JsonPropertyName("aspectRatio")]
	public decimal AspectRatio { get; set; }

	[JsonPropertyName("widthMm")]
	public int WidthMm { get; set; }

	[JsonPropertyName("heightMm")]
	public int HeightMm { get; set; }

	[JsonPropertyName("areaM2")]
	public decimal AreaM2 { get; set; }

	[JsonPropertyName("estimatedWeightKg")]
	public decimal EstimatedWeightKg { get; set; }
}
