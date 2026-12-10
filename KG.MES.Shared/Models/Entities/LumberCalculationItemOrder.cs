using System.ComponentModel.DataAnnotations.Schema;

namespace KG.MES.Shared.Models.Entities;

[Table("lumber_calculation_item_orders")]
public class LumberCalculationItemOrder
{
	[Column("item_id")]
	public Guid ItemId { get; set; }

	[Column("order_id")]
	public Guid OrderId { get; set; }

	// Навигация
	[ForeignKey(nameof(ItemId))]
	public LumberCalculationItem? Item { get; set; }

	[ForeignKey(nameof(OrderId))]
	public Order? Order { get; set; }
}