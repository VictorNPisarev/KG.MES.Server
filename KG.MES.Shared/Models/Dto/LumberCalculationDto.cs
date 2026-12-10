using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto;

/// <summary>
/// Документ «задание на брус» с позициями.
/// </summary>
public class LumberCalculationDto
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

	[JsonPropertyName("items")]
	public List<LumberCalculationItemDto> Items { get; set; } = [];
}