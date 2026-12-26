using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ValidateRequest
{
	[JsonPropertyName("formula")]
	public string Formula { get; set; } = string.Empty;

	[JsonPropertyName("widthMm")]
	public int WidthMm { get; set; }

	[JsonPropertyName("heightMm")]
	public int HeightMm { get; set; }

	[JsonPropertyName("shapeType")]
	public string ShapeType { get; set; } = "RECTANGLE"; // RECTANGLE, TRAPEZOID, TRIANGLE, ARCH, CIRCLE

	[JsonPropertyName("minAngleDeg")]
	public int? MinAngleDeg { get; set; }

	[JsonPropertyName("heelMm")]
	public int? HeelMm { get; set; }

	[JsonPropertyName("radiusMm")]
	public int? RadiusMm { get; set; }

	[JsonPropertyName("diameterMm")]
	public int? DiameterMm { get; set; }

	[JsonPropertyName("supplierCodes")]
	public List<string>? SupplierCodes { get; set; } // Если null — проверка по всем активным профилям
}
