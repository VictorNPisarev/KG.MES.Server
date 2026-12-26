using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class MaxDimensionsResponse
{
	[JsonPropertyName("formula")]
	public string Formula { get; set; } = string.Empty;

	[JsonPropertyName("chambersCount")]
	public int ChambersCount { get; set; }

	[JsonPropertyName("totalThicknessMm")]
	public decimal TotalThicknessMm { get; set; }

	[JsonPropertyName("minWquivalentGlassMm")]
	public decimal MinEquivalentGlassMm { get; set; }

	[JsonPropertyName("minSpacerMm")]
	public int MinSpacerMm { get; set; }

	[JsonPropertyName("profiles")]
	public List<ProfileMaxDimensionsDto> Profiles { get; set; } = [];
}
