using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KG.MES.Shared.Models.Entities;

[Table("lumber_calculation_items")]
public class LumberCalculationItem
{
	[Key]
	[Column("id")]
	public Guid Id { get; set; }

	[Column("calculation_id")]
	public Guid CalculationId { get; set; }

	[Column("section_type")]
	[MaxLength(20)]
	public string SectionType { get; set; } = string.Empty;   // "Lumber" / "GlazingBead"

	[Column("name")]
	[MaxLength(255)]
	public string? Name { get; set; }

	[Column("thickness")]
	public decimal Thickness { get; set; }

	[Column("width")]
	public decimal Width { get; set; }

	[Column("has_glazing_bead")]
	public bool HasGlazingBead { get; set; }

	[Column("wood_type")]
	[MaxLength(255)]
	public string? WoodType { get; set; }

	[Column("is_solid_lamella")]
	public bool IsSolidLamella { get; set; }

	[Column("total_quantity")]
	public decimal TotalQuantity { get; set; }

	[Column("unit")]
	[MaxLength(20)]
	public string Unit { get; set; } = "м";

	// Навигация
	[ForeignKey(nameof(CalculationId))]
	public LumberCalculation? Calculation { get; set; }

	public ICollection<LumberCalculationItemOrder>? ItemOrders { get; set; }
}