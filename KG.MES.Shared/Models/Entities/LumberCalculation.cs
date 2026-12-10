using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KG.MES.Shared.Models.Entities;

[Table("lumber_calculations")]
public class LumberCalculation
{
	[Key]
	[Column("id")]
	public Guid Id { get; set; }

	[Column("production_period_start")]
	public DateTime? ProductionPeriodStart { get; set; }

	[Column("production_period_end")]
	public DateTime? ProductionPeriodEnd { get; set; }

	[Column("created_at")]
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	[Column("created_by")]
	public Guid? CreatedBy { get; set; }

	// Навигация
	[ForeignKey(nameof(CreatedBy))]
	public User? Creator { get; set; }

	public ICollection<LumberCalculationItem>? Items { get; set; }
}