using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto;

public class OrderDto : OrderDtoBase
{
	[JsonPropertyName("is_lumber_calculation_generated")]
	public bool IsLumberCalculationGenerated { get; set; }
}