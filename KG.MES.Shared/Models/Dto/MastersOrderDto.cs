using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto;

public class MastersOrderDto : OrderDtoBase
{
	[JsonPropertyName("customer_name")]
	public string CustomerName { get; set; } = string.Empty;

	[JsonPropertyName("current_workplace_name")]
	public string? CurrentWorkplaceName { get; set; }

	[JsonPropertyName("is_lumber_calculation_generated")]
	public bool IsLumberCalculationGenerated { get; set; }
}