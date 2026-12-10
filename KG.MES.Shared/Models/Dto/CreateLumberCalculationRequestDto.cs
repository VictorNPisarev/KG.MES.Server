using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto;

/// <summary>
/// Запрос на создание задания на брус.
/// </summary>
public class CreateLumberCalculationRequestDto
{
	[JsonPropertyName("production_period_start")]
	public DateTime? ProductionPeriodStart { get; set; }

	[JsonPropertyName("production_period_end")]
	public DateTime? ProductionPeriodEnd { get; set; }

	[JsonPropertyName("items")]
	public List<CreateLumberCalculationItemDto> Items { get; set; } = [];
}

/// <summary>
/// Позиция в запросе на создание.
/// </summary>
public class CreateLumberCalculationItemDto
{
	[JsonPropertyName("section_type")]
	public string SectionType { get; set; } = string.Empty;

	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("thickness")]
	public decimal Thickness { get; set; }

	[JsonPropertyName("width")]
	public decimal Width { get; set; }

	[JsonPropertyName("has_glazing_bead")]
	public bool HasGlazingBead { get; set; }

	[JsonPropertyName("wood_type")]
	public string? WoodType { get; set; }

	[JsonPropertyName("is_solid_lamella")]
	public bool IsSolidLamella { get; set; }

	[JsonPropertyName("total_quantity")]
	public decimal TotalQuantity { get; set; }

	[JsonPropertyName("unit")]
	public string Unit { get; set; } = "м";

	/// <summary>
	/// Номера заказов, вошедших в эту сводную позицию.
	/// </summary>
	[JsonPropertyName("order_numbers")]
	public List<string> OrderNumbers { get; set; } = [];
}