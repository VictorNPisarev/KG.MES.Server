using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ProfileRecommendationDto
{
	[JsonPropertyName("profileCode")]
	public string ProfileCode { get; set; } = string.Empty;

	[JsonPropertyName("profileName")]
	public string ProfileName { get; set; } = string.Empty;

	[JsonPropertyName("geometryStatus")]
	public string GeometryStatus { get; set; } = "Ok"; // Ok, NoWarranty, Error

	[JsonPropertyName("geometryNote")]
	public string? GeometryNote { get; set; }

	[JsonPropertyName("byGlassCategory")]
	public List<CategoryRecommendationDto> ByGlassCategory { get; set; } = [];
}
