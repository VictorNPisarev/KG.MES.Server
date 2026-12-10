using KG.MES.Shared.Models.Dto;

namespace KG.MES.Server.Services.Interfaces;

public interface IOrderService
{
	Task<PaginatedResponse<OrderDto>> GetOrdersAsync(
		int page, int limit, string? sortBy, string? sortOrder, List<Guid>? workplaceIds, string? orderNumber, Guid? currentUserId, 
		Guid? currentRoleId, List<FilterCondition>? filters = null);
	Task<bool> AddFavoriteAsync(Guid userId, Guid orderId);
	Task<bool> RemoveFavoriteAsync(Guid userId, Guid orderId);
	Task<List<OrderDto>> GetFavoriteOrdersAsync(Guid userId);
	Task<List<SalesOrderDto>> GetFavoriteSalesOrdersAsync(Guid userId);
	Task<OrderDetailDto?> GetOrderByIdAsync(Guid orderId);
	Task<OrderDetailDto?> GetOrderByNumberAsync(string orderNumber);
	Task<List<OrderTraceDto>> GetOrderTraceByNumberAsync(string orderNumber);
	Task<List<WorkplaceOrderDto>> GetPendingOrdersForWorkplaceAsync(Guid workplaceId);
	Task<List<WorkplaceOrderDto>> GetActiveOrdersForWorkplaceAsync(Guid workplaceId);
	Task<List<WorkplaceOrderDto>> GetActiveAndPendingOrdersForWorkplaceAsync(Guid workplaceId);
	Task<CreateOrderResultDto> CreateOrderAsync(OrderRequestDto request);
	Task<OperationResultDto> BeginOrderWorkplaceAsync(Guid productionOrderId, Guid workplaceId, Guid? userId, string notes, string source);
	Task<OperationResultDto> CompleteOrderWorkplaceAsync(Guid productionOrderId, Guid workplaceId, Guid? userId, string notes, string source);
	Task<SetFootprintResultDto> SetOrderFootprintStatusAsync(Guid productionOrderId, Guid workplaceId, string status, Guid? userId, string notes);
	Task<BatchUpdateResultDto> UpdateOrderFootprintBatchAsync(Guid productionOrderId, List<FootprintItemDto> footprints, Guid? userId, string notes);
	Task<List<OrderCommentDto>> GetOrderCommentsAsync(Guid orderId);
	Task<OrderCommentDto> AddOrderCommentAsync(Guid orderId, Guid? userId, string content);
	Task<OrderCommentDto> AddProductionOrderCommentAsync(Guid orderId, Guid productionOrderId, Guid? userId, string content);
	Task<OrderCommentDto> AddSupplyCommentAsync(Guid orderId, Guid supplyTypeId, Guid? userId, string content);
	Task<OrderCommentDto> UpdateOrderCommentAsync(Guid orderId, Guid commentId, string content);
	Task<SetOrderStatusResultDto> SetOrderCompleteAsync(Guid orderId, Guid? userId, string? content);
	Task<SetOrderStatusResultDto> SetOrderDepartureAsync(Guid orderId, Guid? userId, string? content);
	Task<OrderCommercialDto?> GetOrderCommercialAsync(Guid orderId);
	Task<OrderCommercialDto> UpdateOrderCommercialAsync(Guid orderId, OrderCommercialRequestDto dto);
	Task<List<CustomerDto>> GetCustomersAsync(string? search = null);
	Task<PaginatedResponse<SalesOrderDto>> GetSalesOrdersAsync(
		int page, int limit, string? sortBy, string? sortOrder,
		List<Guid>? workplaceIds, string? orderNumber,
		string? customerName, Guid? managerId,
		Guid? currentUserId, Guid? currentRoleId);
	Task<List<NotificationGroupDto<SalesOrderDto>>> GetNewSalesOrdersAsync(Guid userId, Guid? roleId);
	Task<OrderRequestDto?> GetOrderForEditAsync(Guid orderId);
	Task<bool> UpdateOrderAsync(Guid orderId, OrderRequestDto dto);
	Task<bool> DeleteOrderAsync(Guid orderId);
	Task<FilterFacetsResponseDto> GetFilterFacetsAsync<TDto>(FilterFacetsRequestDto request) where TDto : class;
	Task<List<NotificationGroupDto<OrderDto>>> GetNewOrdersAsync(Guid userId, Guid? roleId);
	Task<List<OrderOperationLogDto>?> GetOrderOperationLogsAsync(string identifier);

	// === Lumber Calculations (задания на брус) ===
	Task<LumberCalculationDto> CreateLumberCalculationAsync(CreateLumberCalculationRequestDto request, Guid? createdBy);
	Task<LumberCalculationDto?> GetLumberCalculationAsync(Guid id);
	Task<PaginatedResponse<LumberCalculationListItemDto>> GetLumberCalculationsAsync(int page, int limit);
	Task<bool> DeleteLumberCalculationAsync(Guid id);
}