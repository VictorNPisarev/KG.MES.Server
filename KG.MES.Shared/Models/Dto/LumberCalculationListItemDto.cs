using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto;

/// <summary>
/// Краткая информация о документе (для списка).
/// </summary>
public class LumberCalculationListItemDto
{
	[JsonPropertyName("id")]
	public Guid Id { get; set; }

	[JsonPropertyName("production_period_start")]
	public DateTime? ProductionPeriodStart { get; set; }

	[JsonPropertyName("production_period_end")]
	public DateTime? ProductionPeriodEnd { get; set; }

	[JsonPropertyName("created_at")]
	public DateTime CreatedAt { get; set; }

	[JsonPropertyName("created_by")]
	public Guid? CreatedBy { get; set; }

	[JsonPropertyName("created_by_name")]
	public string? CreatedByName { get; set; }

	[JsonPropertyName("items_count")]
	public int ItemsCount { get; set; }

	[JsonPropertyName("total_quantity")]
	public decimal TotalQuantity { get; set; }

	[JsonPropertyName("orders_count")]
	public int OrdersCount { get; set; }
}