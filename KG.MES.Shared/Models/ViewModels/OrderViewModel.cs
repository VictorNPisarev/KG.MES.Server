using KG.MES.Shared.Attributes;
using KG.MES.Shared.Models.Dto;
using Mapster;

namespace KG.MES.Shared.Models.ViewModels;

public class OrderViewModel
{
	public Guid Id { get; set; }

	[Column("№ заказа", Order = 1, Sortable = true, IconConditions = new[] { "IsClaim:Claim", 
																			"IsEconom:Econom", 
																			"IsNew:New", 
																			"IsLumberCalculationGenerated:LumberCalculation" })]
	public string OrderNumber { get; set; } = string.Empty;

	[Column("Статус", Order = 3, IsBadge = true, DisplayGroup = "workplace_name", Sortable = true, ShowCompletionCheck = true,
		IconConditions = new[] { "IsCompletedOnCurrentWorkplace:WorkplaceComplete", "IsLumberCalculationGenerated:LumberCalculation" })]
	public string? CurrentStatus { get; set; }

	[Column("Дата запуска", Order = 4, DisplayFormat = "dd.MM.yyyy", Sortable = true)]
	public DateTime? RtmDate { get; set; }

	[Column("Готовность", Order = 5, DisplayFormat = "dd.MM.yyyy", Sortable = true)]
	public DateTime? ReadyDate { get; set; }

	[Column("Окна, шт", Order = 6, ShowTotal = true)]
	public int WindowCount { get; set; }

	[Column("Окна, м2", Order = 7, ShowTotal = true, DisplayFormat = "F2")]
	public double? WindowArea { get; set; }

	[Column("Щитовые, шт", Order = 8, ShowTotal = true)]
	public int PlateCount { get; set; }

	[Column("Щитовые, м2", Order = 9, ShowTotal = true, DisplayFormat = "F2")]
	public double? PlateArea { get; set; }

	[Column("Обсада, шт", Order = 10, ShowTotal = true)]
	public int BuckCount { get; set; }

	[Column("Обсада, м2", Order = 11, ShowTotal = true, DisplayFormat = "F2")]
	public double? BuckArea { get; set; }

	[Column("Эконом", Order = 12, IsBadge = true, Filterable = true)]
	public bool IsEconom { get; set; }

	[Column("Рекламация", Order = 13, IsBadge = true, Filterable = true)]
	public bool IsClaim { get; set; }

	[Column("Оплачен, не запущен", Order = 14, IsBadge = true, Filterable = true)]
	public bool IsOnlyPaid { get; set; }

	[Column("2-стор. покраска", Order = 15, IsBadge = true, Filterable = true)]
	public bool IsTwoSidePaint { get; set; }
	public string? ProductionOrderId { get; set; }

	public string? CurrentWorkplaceId { get; set; }

	[Column("Контрагент", Visible = false)]
	public string CustomerName { get; set; } = string.Empty;

	public string? CurrentWorkplaceName { get; set; }

	[Column("Станок", Order = 16, Visible = true, IsBadge = true, Filterable = true)]
	public string? Machine { get; set; }

	public bool IsNew { get; set; }

	public bool IsFavorite { get; set; }



	[Column("***", Order = 2, Visible = false, IconConditions = new[] { "IsClaim:Claim",
																		"IsEconom:Econom",
																		"IsOnlyPaid:Paid",
																		"IsTwoSidePaint:TwoSidePaint",
																		"IsOnlyPlate:Plate", 
																		"IsLumberCalculationGenerated:LumberCalculation" })]
	public string OrderFlags { get; } = string.Empty;

	public bool IsOnlyPlate
	{
		get
		{
			return WindowCount == 0 && PlateCount > 0;
		}
	}

	public bool IsCompletedOnCurrentWorkplace { get; set; }

	public bool IsLumberCalculationGenerated { get; set; }

	public OrderViewModel() {}

	public OrderViewModel(OrderDto orderDto)
	{
		orderDto.Adapt(this);
	}
}