using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ProfileMinSpecsDto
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
	public List<CategoryMinSpecDto> ByGlassCategory { get; set; } = [];
}
