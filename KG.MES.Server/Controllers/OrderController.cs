
using KG.MES.Shared.Models.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KG.MES.Server.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public partial class OrderController : BaseController
{
	#region POST
	
	// POST: api/orders
	[HttpPost("orders")]
	[HttpPost("orders/create")]
	public Task<IActionResult> CreateOrder([FromBody] OrderRequestDto request) => CreateOrderHandler(request);

	// POST: api/orders/operations/start
	[HttpPost("orders/operations/start")]
	[HttpPost("operations/start")]
	[AllowAnonymous]
	public Task<IActionResult> BeginOrderWorkplace([FromBody] BeginWorkplaceRequestDto request) => BeginOrderWorkplaceHandler(request);

	// POST: api/orders/operations/complete
	[HttpPost("orders/operations/complete")]
	[HttpPost("operations/complete")]
	[AllowAnonymous]
	public Task<IActionResult> CompleteOrderWorkplace([FromBody] CompleteWorkplaceRequestDto request) => CompleteOrderWorkplaceHandler(request);

	// POST: api/orders/{orderId}/complete
	[HttpPost("orders/{orderId}/complete")]
	public Task<IActionResult> OrderComplete(Guid orderId) => SetOrderCompleteHandler(orderId);

	// POST: api/orders/{orderId}/departure
	[HttpPost("orders/{orderId}/departure")]
	public Task<IActionResult> OrderDeparture(Guid orderId) => SetOrderDepartureHandler(orderId);

	// POST: api/orders/{orderId}/comments
	[HttpPost("orders/{orderId}/comments")]
	public Task<IActionResult> AddOrderComment(Guid orderId, [FromBody] AddCommentRequestDto request) => AddOrderCommentHandler(orderId, request);

	// POST: api/orders/{orderId}/productionOrderComments
	[HttpPost("orders/{orderId}/productionOrderComments")]
	public Task<IActionResult> AddProductionOrderComment(Guid orderId, [FromBody] AddProductionOrderCommentRequestDto request)
		=> AddProductionOrderCommentHandler(orderId, request);

	// POST: api/orders/{orderId}/OrderSupplyComments
	[HttpPost("orders/{orderId}/OrderSupplyComments")]
	public Task<IActionResult> AddSupplyComment(Guid orderId, [FromBody] AddSupplyCommentRequestDto request) => AddSupplyCommentHandler(orderId, request);

	// POST: api/orders/fasets
	[HttpPost("orders/facets")]
	[AllowAnonymous]
	public Task<IActionResult> GetFilterFacets([FromBody] FilterFacetsRequestDto request) => GetFilterFacetsHandler(request);

	// POST: api/orders/{orderId}/favorite
	[HttpPost("orders/{orderId}/favorite")]
	public Task<IActionResult> AddFavorite(Guid orderId) => AddFavoriteHandler(orderId);

	// POST: api/orders/lumber-calculations
	[HttpPost("orders/lumber-calculations")]
	public Task<IActionResult> CreateLumberCalculation([FromBody] CreateLumberCalculationRequestDto request)
		=> CreateLumberCalculationHandler(request);

	#endregion POST


	#region GET

	// GET: api/orders
	[HttpGet("orders")]
	[AllowAnonymous]
	public Task<IActionResult> GetOrders([FromQuery] int page = 1, [FromQuery] int limit = 50, [FromQuery] string? sortBy = "ReadyDate",
			[FromQuery] string? sortOrder = "asc", [FromQuery] string? orderNumber = null, 
			[FromQuery] Guid? workplaceId = null, [FromQuery] List<Guid>? workplaceIds = null, [FromQuery] string? filters = null)
		=> GetOrdersHandler(page, limit, sortBy, sortOrder, orderNumber, workplaceId, workplaceIds, filters);

	// GET: api/orders/pending?workplaceId=...
	[HttpGet("orders/pending")]
	public Task<IActionResult> GetPendingOrdersCompatible([FromQuery] Guid workplaceId) => GetPendingOrdersHandler(workplaceId);

	// GET: api/orders/workplaces/{workplaceId}/pending
	[HttpGet("orders/workplaces/{workplaceId}/pending")]
	public Task<IActionResult> GetPendingOrders(Guid workplaceId) => GetPendingOrdersHandler(workplaceId);

	// GET: api/orders/active?workplaceId=...
	[HttpGet("orders/active")]
	public Task<IActionResult> GetActiveOrdersCompatible([FromQuery] Guid workplaceId) => GetActiveOrdersHandler(workplaceId);

	// GET: api/orders/workplaces/{workplaceId}/active
	[HttpGet("orders/workplaces/{workplaceId}/active")]
	public Task<IActionResult> GetActiveOrders(Guid workplaceId) => GetActiveOrdersHandler(workplaceId);

	// GET: api/orders/in-work?workplaceId=...
	[HttpGet("orders/in-work")]
	[AllowAnonymous]
	public Task<IActionResult> GetActiveAndPendingOrdersCompatible([FromQuery] Guid workplaceId) => GetActiveAndPendingOrdersHandler(workplaceId);

	// GET: api/orders/workplaces/{workplaceId}/in-work
	[HttpGet("orders/workplaces/{workplaceId}/in-work")]
	public Task<IActionResult> GetActiveAndPendingOrders(Guid workplaceId) => GetActiveAndPendingOrdersHandler(workplaceId);

	// GET: api/orders/{identifier}/trace  
	[HttpGet("orders/{identifier}/trace")]
	[AllowAnonymous]
	public Task<IActionResult> GetOrderTrace(string identifier) => GetOrderTraceHandler(identifier);

	// GET: api/orders/{orderId}/comments
	[HttpGet("orders/{orderId}/comments")]
	public Task<IActionResult> GetOrderComments(Guid orderId) => GetOrderCommentsHandler(orderId);

	// GET: api/orders/{orderId}/commercial
	[HttpGet("orders/{orderId}/commercial")]
	public Task<IActionResult> GetOrderCommercial(Guid orderId) => GetOrderCommercialHandler(orderId);

	// GET: api/orders/{identifier}/operation-logs
	[HttpGet("orders/{identifier}/operation-logs")]
	public Task<IActionResult> GetOrderOperationLogs(string identifier) => GetOrderOperationLogsHandler(identifier);

	// GET: api/orders/{orderId}/edit
	[HttpGet("orders/{orderId}/edit")]
	public Task<IActionResult> GetOrderForEdit(Guid orderId) => GetOrderForEditHandler(orderId);

	// GET: api/orders/new
	[HttpGet("orders/new")]
	public Task<IActionResult> GetNewOrders() => GetNewOrdersHandler();

	// GET: api/orders/favorites
	[HttpGet("orders/favorites")]
	public Task<IActionResult> GetFavorites() => GetFavoritesHandler();

	// GET: api/orders/{identifier}
	[HttpGet("orders/{identifier}")]
	public Task<IActionResult> GetOrderByIdentifier(string identifier) => GetOrderByIdentifierHandler(identifier);

	// GET: api/orders/lumber-calculations
	[HttpGet("orders/lumber-calculations")]
	public Task<IActionResult> GetLumberCalculations([FromQuery] int page = 1, [FromQuery] int limit = 50)
		=> GetLumberCalculationsHandler(page, limit);

	// GET: api/orders/lumber-calculations/{id}
	[HttpGet("orders/lumber-calculations/{id}")]
	public Task<IActionResult> GetLumberCalculation(Guid id)
		=> GetLumberCalculationHandler(id);

	#endregion GET


	#region PUT

	// PUT: api/orders/footprint/{productionOrderId}/workplace/{workplaceId}
	[HttpPut("orders/footprint/{productionOrderId}/workplace/{workplaceId}")]
	[HttpPut("traces/{productionOrderId}/workplace/{workplaceId}")]
	public Task<IActionResult> SetOrderFootprintStatus(Guid productionOrderId, Guid workplaceId, [FromBody] SetFootprintStatusRequestDto request)
		=> SetOrderFootprintStatusHandler(productionOrderId, workplaceId, request);

	// PUT: api/orders/footprint/{productionOrderId}/batch
	[HttpPut("orders/footprint/{productionOrderId}/batch")]
	public Task<IActionResult> UpdateOrderFootprintBatch(Guid productionOrderId, [FromBody] UpdateFootprintBatchRequest request)
		=> UpdateOrderFootprintBatchHandler(productionOrderId, request);

	// PUT: api/orders/{orderId}/comments/{commentId}
	[HttpPut("orders/{orderId}/comments/{commentId}")]
	public Task<IActionResult> UpdateOrderComment(Guid orderId, Guid commentId, [FromBody] UpdateCommentRequestDto request)
		=> UpdateOrderCommentHandler(orderId, commentId, request);

	// PUT: api/orders/{orderId}/commercial
	[HttpPut("orders/{orderId}/commercial")]
	public Task<IActionResult> UpdateOrderCommercial(Guid orderId, [FromBody] OrderCommercialRequestDto request)
		=> UpdateOrderCommercialHandler(orderId, request);

	// PUT: api/orders/{orderId}
	[HttpPut("orders/{orderId}")]
	public Task<IActionResult> UpdateOrder(Guid orderId, [FromBody] OrderRequestDto dto) => UpdateOrderHandler(orderId, dto);

	#endregion PUT

	
	#region DELETE
	
	// DELETE: api/orders/{orderId}
	[HttpDelete("orders/{orderId}")]
	public Task<IActionResult> DeleteOrder(Guid orderId) => DeleteOrderHandler(orderId);

	// DELETE: api/orders/{orderId}/favorite
	[HttpDelete("orders/{orderId}/favorite")]
	public Task<IActionResult> RemoveFavorite(Guid orderId) => RemoveFavoriteHandler(orderId);

	// DELETE: api/orders/lumber-calculations/{id}
	[HttpDelete("orders/lumber-calculations/{id}")]
	public Task<IActionResult> DeleteLumberCalculation(Guid id)
		=> DeleteLumberCalculationHandler(id);

	#endregion DELETE
}