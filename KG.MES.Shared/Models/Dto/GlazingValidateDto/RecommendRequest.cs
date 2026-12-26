using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class RecommendRequest
{
	[JsonPropertyName("widthMm")]
	public int WidthMm { get; set; }

	[JsonPropertyName("heightMm")]
	public int HeightMm { get; set; }

	[JsonPropertyName("chambersCount")]
	public int ChambersCount { get; set; } = 2; // 1 = СПО, 2 = СПД

	[JsonPropertyName("supplierCodes")]
	public List<string>? SupplierCodes { get; set; }
}
