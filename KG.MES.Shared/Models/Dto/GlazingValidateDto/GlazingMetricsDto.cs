using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class GlazingMetricsDto
{
	[JsonPropertyName("areaM2")]
	public decimal AreaM2 { get; set; }

	[JsonPropertyName("aspectRatio")]
	public decimal AspectRatio { get; set; }

	[JsonPropertyName("isSquareShape")]
	public bool IsSquareShape { get; set; }

	[JsonPropertyName("weightKg")]
	public decimal WeightKg { get; set; }

	[JsonPropertyName("totalThicknessMm")]
	public decimal TotalThicknessMm { get; set; }

	[JsonPropertyName("miEquivalentGlassMm")]
	public decimal MinEquivalentGlassMm { get; set; }
	public int ChambersCount { get; set; }
}
