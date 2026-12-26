using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class RecommendResponse
{
	[JsonPropertyName("widthMm")]
	public int WidthMm { get; set; }

	[JsonPropertyName("heightMm")]
	public int HeightMm { get; set; }

	[JsonPropertyName("chambersCount")]
	public int ChambersCount { get; set; }

	[JsonPropertyName("areaM2")]
	public decimal AreaM2 { get; set; }

	[JsonPropertyName("aspectRatio")]
	public decimal AspectRatio { get; set; }

	[JsonPropertyName("profiles")]
	public List<ProfileRecommendationDto> Profiles { get; set; } = [];
}
