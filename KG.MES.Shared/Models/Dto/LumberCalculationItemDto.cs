using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto;

/// <summary>
/// Сводная позиция задания на брус.
/// </summary>
public class LumberCalculationItemDto
{
	[JsonPropertyName("id")]
	public Guid Id { get; set; }

	[JsonPropertyName("section_type")]
	public string SectionType { get; set; } = string.Empty;   // "Lumber" / "GlazingBead"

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

	[JsonPropertyName("order_ids")]
	public List<Guid> OrderIds { get; set; } = [];

	[JsonPropertyName("order_numbers")]
	public List<string> OrderNumbers { get; set; } = [];
}