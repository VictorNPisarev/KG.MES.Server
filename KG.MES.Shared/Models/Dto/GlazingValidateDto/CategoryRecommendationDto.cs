using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class CategoryRecommendationDto
{
	[JsonPropertyName("category")]
	public string Category { get; set; } = string.Empty; // RAW, TEMPERED, TRIPLEX
	
	[JsonPropertyName("isPossible")]
	public bool IsPossible { get; set; }

	[JsonPropertyName("reason")]
	public string? Reason { get; set; }

	[JsonPropertyName("minFormula")]
	public string? MinFormula { get; set; }

	[JsonPropertyName("minOuterGlass")]
	public string? MinOuterGlass { get; set; }

	[JsonPropertyName("minInnerGlass")]
	public string? MinInnerGlass { get; set; }

	[JsonPropertyName("minSpacerMm")]
	public int? MinSpacerMm { get; set; }

	[JsonPropertyName("minTotalThicknessMm")]
	public decimal? MinTotalThicknessMm { get; set; }

	[JsonPropertyName("estimatedWeightKg")]
	public decimal? EstimatedWeightKg { get; set; }
}
