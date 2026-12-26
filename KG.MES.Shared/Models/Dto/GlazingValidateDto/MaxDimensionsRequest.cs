using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class MaxDimensionsRequest
{
	[JsonPropertyName("formula")]
	public string Formula { get; set; } = string.Empty;

	[JsonPropertyName("supplierCodes")]
	public List<string>? SupplierCodes { get; set; } // Если null — считаем по всем активным профилям
}
