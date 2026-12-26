using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class CategoryMinSpecDto
{
	[JsonPropertyName("category")]
	public string Category { get; set; } = string.Empty; // RAW, TEMPERED, TRIPLEX

	[JsonPropertyName("isPossible")]
	public bool IsPossible { get; set; }

	[JsonPropertyName("reason")]
	public string? Reason { get; set; }

	[JsonPropertyName("minOuterGlassThicknessMm")]
	public decimal? MinOuterGlassThicknessMm { get; set; }

	[JsonPropertyName("minInnerGlassThicknessMm")]
	public decimal? MinInnerGlassThicknessMm { get; set; }
	
	[JsonPropertyName("minSpacerThicknessMm")]
	public int? MinSpacerThicknessMm { get; set; }

	[JsonPropertyName("minTotalPackageThicknessMm")]
	public decimal? MinTotalPackageThicknessMm { get; set; }
}
