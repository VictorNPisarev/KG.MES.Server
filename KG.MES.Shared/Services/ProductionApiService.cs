using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Models.ViewModels;
using KG.MES.Shared.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using KG.MES.Shared.Models.Dto.Glazing;

namespace KG.MES.Shared.Services;

public class ProductionApiService : AuthorizedApiService
{
	private readonly ILogger<ProductionApiService> logger;
	private readonly IConfiguration configuration;

	private static readonly JsonSerializerOptions jsonOptions = new()
	{
		Converters = { new TotalsDtoConverter() },
		PropertyNameCaseInsensitive = true
	};

	private string BaseUrl => configuration["ProductionApi:BaseUrl"] ?? "http://192.168.0.179:3031/api";
	private int TimeoutSeconds => configuration.GetValue<int>("ProductionApi:TimeoutSeconds", 30);
	private int RetryCount => configuration.GetValue<int>("ProductionApi:RetryCount", 3);


	public ProductionApiService(
		HttpClient httpClient,
		ILogger<ProductionApiService> logger,
		IConfiguration configuration,
		IServiceProvider serviceProvider) : base(httpClient, serviceProvider)
	{
		this.configuration = configuration;
		this.logger = logger;
	}

	/// <summary>
	/// POST запись нового заказ в бд
	/// </summary>
	/// <param name="order"></param>
	/// <param name="dto"></param>
	/// <returns></returns>
	public async Task<bool> ExportToProductionAsync(ProductionOrderExportDto dto)
	{
		EnsureAuthorization();

		var retries = 0;

		while (retries < RetryCount)
		{
			try
			{
				using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));

				var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions
				{
					PropertyNamingPolicy = JsonNamingPolicy.CamelCase
				});

				var content = new StringContent(json, Encoding.UTF8, "application/json");

				var response = await httpClient.PostAsync($"{BaseUrl}/orders/create", content, cts.Token);

				if (response.IsSuccessStatusCode)
				{
					logger.LogInformation("Order {OrderNumber} sent to production successfully", dto.OrderNumber);
					return true;
				}

				var error = await response.Content.ReadAsStringAsync(cts.Token);
				logger.LogWarning("Attempt {Retry}/{RetryCount} failed: {StatusCode} - {Error}",
					retries + 1, RetryCount, response.StatusCode, error);
			}
			catch (TaskCanceledException)
			{
				logger.LogWarning("Attempt {Retry}/{RetryCount} timeout after {Timeout} seconds",
					retries + 1, RetryCount, TimeoutSeconds);
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Attempt {Retry}/{RetryCount} failed", retries + 1, RetryCount);
			}

			retries++;

			if (retries < RetryCount)
			{
				await Task.Delay(1000 * retries); // экспоненциальная задержка
			}
		}

		logger.LogError("Failed to send order {OrderNumber} to production after {RetryCount} attempts",
			dto.OrderNumber, RetryCount);

		return false;
	}

	/// <summary>
	/// GET заказов
	/// </summary>
	/// <param name="status"></param>
	/// <param name="number"></param>
	/// <param name="page"></param>
	/// <param name="limit"></param>
	/// <param name="sortBy"></param>
	/// <param name="sortOrder"></param>
	/// <returns></returns>
	public async Task<PaginatedResponse<OrderDto>> GetOrdersAsync(
		string? status = null,
		string? number = null,
		int page = 1,
		int limit = 50,
		string? sortBy = null,
		string? sortOrder = null)
	{
		try
		{
			EnsureAuthorization();

			// Поиск по номеру
			if (!string.IsNullOrEmpty(number))
			{
				var orderUrl = $"{BaseUrl}/orders/{Uri.EscapeDataString(number)}";
				var order = await httpClient.GetFromJsonAsync<OrderDto>(orderUrl);

				return new PaginatedResponse<OrderDto>
				{
					Data = order != null ? [order] : [],
					Pagination = new PaginationInfo { Page = 1, Limit = 1, Total = order != null ? 1 : 0, Pages = 1 }
				};
			}

			// Список с пагинацией и сортировкой
			/*var endpoint = status != null
				? $"orders/{Uri.EscapeDataString(status.ToString() ?? string.Empty)}"
				: "orders/all";*/
			var endpoint = "orders/all";

			var queryParams = new List<string>
			{
				$"page={page}",
				$"limit={limit}"
			};

			if (!string.IsNullOrEmpty(sortBy))
				queryParams.Add($"sortBy={Uri.EscapeDataString(sortBy)}");

			if (!string.IsNullOrEmpty(sortOrder))
				queryParams.Add($"sortOrder={Uri.EscapeDataString(sortOrder)}");

			var listUrl = $"{BaseUrl}/{endpoint}?" + string.Join("&", queryParams);

			logger.LogInformation("Fetching orders: {Url}", listUrl);

			var response = await httpClient.GetFromJsonAsync<PaginatedResponse<OrderDto>>(listUrl);
			return response ?? new PaginatedResponse<OrderDto>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching orders from API");
			return new PaginatedResponse<OrderDto>();
		}
	}

	public async Task<bool> TestConnectionAsync()
	{
		try
		{
			EnsureAuthorization();

			using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
			var response = await httpClient.GetAsync($"{BaseUrl}/health", cts.Token);
			return response.IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<PaginatedResponse<OrderDto>> GetOrdersAsync(
		Guid? workplaceId = null,
		string? orderNumber = null,
		int page = 1,
		int limit = 50,
		string? sortBy = null,
		string? sortOrder = null)
	{
		try
		{
			EnsureAuthorization();

			var queryParams = new Dictionary<string, string>
			{
				["page"] = page.ToString(),
				["limit"] = limit.ToString()
			};

			var endpoint = "orders/all";

			if (workplaceId.HasValue && workplaceId != Guid.Empty)
			{
				endpoint = "orders";
				queryParams["workplaceId"] = workplaceId.Value.ToString();
			}

			if (!string.IsNullOrEmpty(orderNumber))
			{
				endpoint = "orders";
				queryParams["number"] = Uri.EscapeDataString(orderNumber);
			}

			if (!string.IsNullOrEmpty(sortBy))
				queryParams["sortBy"] = Uri.EscapeDataString(sortBy);

			if (!string.IsNullOrEmpty(sortOrder))
				queryParams["sortOrder"] = Uri.EscapeDataString(sortOrder);

			var query = string.Join("&", queryParams.Select(kv => $"{kv.Key}={kv.Value}"));
			var listUrl = $"{BaseUrl}/{endpoint}?" + query;//string.Join("&", queryParams);

			logger.LogInformation("Fetching orders: {Url}", listUrl);

			var response = await httpClient.GetFromJsonAsync<PaginatedResponse<OrderDto>>(listUrl);
			return response ?? new PaginatedResponse<OrderDto>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching orders");
			return new PaginatedResponse<OrderDto>();
		}
	}

	public async Task<PaginatedResponse<T>> GetOrdersAsync<T>(
		string endpoint,  // "orders/all" или "orders/masters" или "orders/supply"
		//string? status = null,
		Guid? workplaceId = null,
		Guid[]? workplaceIds = null,
		string? orderNumber = null,
		int page = 1,
		int limit = 50,
		string? sortBy = null,
		string? sortOrder = null,
		List<FilterCondition>? filters = null)
	{
		var queryUrl = string.Empty;
		try
		{
			EnsureAuthorization();

			var queryParams = new Dictionary<string, string>
				{
					["page"] = page.ToString(),
					["limit"] = limit.ToString()
				};

			//if (!string.IsNullOrEmpty(status))
			//	queryParams["status"] = status;

			if (workplaceId.HasValue && workplaceId != Guid.Empty)
				queryParams["workplaceId"] = workplaceId.Value.ToString();

			if (!string.IsNullOrEmpty(orderNumber))
				queryParams["orderNumber"] = orderNumber;

			if (!string.IsNullOrEmpty(sortBy))
				queryParams["sortBy"] = sortBy;

			if (!string.IsNullOrEmpty(sortOrder))
				queryParams["sortOrder"] = sortOrder;

			if (filters?.Count > 0)
			{
				var filtersJson = JsonSerializer.Serialize(filters);
				queryParams["filters"] = filtersJson;
			}

			var query = string.Join("&", queryParams.Select(kv => $"{kv.Key}={kv.Value}"));

			if (workplaceIds?.Length > 0)
			{
				foreach (var id in workplaceIds)
					query += $"&workplaceIds={id}";
			}

			var url = $"{BaseUrl}/{endpoint}?{query.TrimStart('&')}";

			queryUrl = url;

			var result = await httpClient.GetFromJsonAsync<PaginatedResponse<T>>(url, jsonOptions)
				?? new PaginatedResponse<T>();

			return result;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error method GetOrdersAsync<T>");
			return new PaginatedResponse<T>();
		}
	}

	public async Task<OrderDto?> GetOrderByIdAsync(Guid id)
	{
		try
		{
			EnsureAuthorization();

			return await httpClient.GetFromJsonAsync<OrderDto>($"{BaseUrl}/orders/{id}");
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching order {Id}", id);
			return null;
		}
	}

	public async Task<List<WorkplaceDto>> GetActiveWorkplacesAsync()
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.GetFromJsonAsync<List<WorkplaceDto>>($"{BaseUrl}/workplaces/active");
			return response ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching active workplaces");
			return [];
		}
	}

	// GET /api/workplaces/all
	public async Task<List<WorkplaceDto>> GetAllWorkplacesAsync()
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.GetFromJsonAsync<List<WorkplaceDto>>($"{BaseUrl}/workplaces/all");
			return response ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching all workplaces");
			return [];
		}
	}

	// GET /api/workplaces/{id}
	public async Task<WorkplaceDto?> GetWorkplaceByIdAsync(Guid id)
	{
		try
		{
			EnsureAuthorization();

			return await httpClient.GetFromJsonAsync<WorkplaceDto>($"{BaseUrl}/workplaces/{id}");
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching workplace {Id}", id);
			return null;
		}
	}

	public async Task<bool> UpdateOrderStatusAsync(Guid id, string status)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PutAsJsonAsync(
				$"{BaseUrl}/orders/{id}/status",
				new { status });
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error updating status for order {Id}", id);
			return false;
		}
	}

	public async Task<bool> UpdateMasterNotesAsync(Guid id, string notes)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PutAsJsonAsync(
				$"{BaseUrl}/orders/{id}/notes",
				new { masterNotes = notes });
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error updating notes for order {Id}", id);
			return false;
		}
	}

	/// <summary>
	/// Запрос к API для получекния подробной информации для конкретного заказа
	/// с указание Api endpoint
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="endpoint"></param>
	/// <param name="id"></param>
	/// <returns></returns>
	public async Task<T?> GetOrderByIdAsync<T>(string endpoint, Guid id)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/{endpoint}/{id}";
			return await httpClient.GetFromJsonAsync<T>(url);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching order {Id}", id);
			return default;
		}
	}

	/// <summary>
	/// Получение трекинга заказа на производстве
	/// </summary>
	/// <param name="orderId"></param>
	/// <returns></returns>
	public async Task<OrderTraceDto?> GetOrderTraceAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/{orderId}/trace";
			var response = await httpClient.GetFromJsonAsync<OrderTraceResponse>(url);
			return response?.OrderTraces?.FirstOrDefault();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching trace for order {Id}", orderId);
			return null;
		}
	}

	/// <summary>
	/// Получение данных снабжения заказа
	/// </summary>
	/// <param name="orderId"></param>
	/// <returns></returns>
	public async Task<List<OrderSupplyDto>> GetOrderSuppliesAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/{orderId}/supplies";
			var supplies = await httpClient.GetFromJsonAsync<List<OrderSupplyDto>>(url)
							?? [];

			return supplies;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching supplies for order {Id}", orderId);
			return [];
		}
	}

	public async Task<bool> UpdateOrderSuppliesAsync(Guid orderId, List<UpdateSupplyItemRequest> supplies)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/{orderId}/supplies";
			Console.WriteLine($"UpdateOrderSuppliesAsync url: {url}");
			var body = new { supplies };
			
			var response = await httpClient.PutAsJsonAsync(url, body);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error updating supplies for order {Id}", orderId);
			return false;
		}
	}

	public async Task<List<SupplyConditionDto>> GetSupplyConditionsAsync()
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/supplies/conditions";
			return await httpClient.GetFromJsonAsync<List<SupplyConditionDto>>(url)
					?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching supply conditions");
			return [];
		}
	}

	public async Task<List<SupplyTypeDto>> GetSupplyTypesAsync()
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/supplies/types";
			return await httpClient.GetFromJsonAsync<List<SupplyTypeDto>>(url)
					?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching supply types");
			return [];
		}
	}

	public async Task<List<OrderCommentDto>> GetOrderCommentsAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/{orderId}/comments";
			return await httpClient.GetFromJsonAsync<List<OrderCommentDto>>(url)
					?? new List<OrderCommentDto>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching comments for order {Id}", orderId);
			return new List<OrderCommentDto>();
		}
	}

	public async Task<bool> SaveSupplyCommentAsync(Guid orderId, OrderCommentViewModel comment)
	{
		try
		{
			EnsureAuthorization();

			Console.WriteLine($"SaveCommentAsync orderId:{orderId}");
			HttpResponseMessage response;
			if (comment.IsNew)
			{
				// POST /api/orders/{orderId}/comments
				response = await httpClient.PostAsJsonAsync(
					$"{BaseUrl}/orders/{orderId}/OrderSupplyComments",
					new { content = comment.Content });

				return response.IsSuccessStatusCode;

			}
			else
			{
				return await UpdateCommentAsync(orderId, comment);
			}
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error saving comment for order {OrderId}", orderId);
			return false;
		}
	}

	public async Task<bool> SaveProductionOrderCommentAsync(Guid orderId, OrderCommentViewModel comment)
	{
		try
		{
			EnsureAuthorization();

			Console.WriteLine($"SaveCommentAsync orderId:{orderId}");
			HttpResponseMessage response;
			if (comment.IsNew)
			{
				// POST /api/orders/{orderId}/comments
				response = await httpClient.PostAsJsonAsync(
					$"{BaseUrl}/orders/{orderId}/productionOrderComments",
					new { content = comment.Content });

				return response.IsSuccessStatusCode;

			}
			else
			{
				return await UpdateCommentAsync(orderId, comment);
			}
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error saving comment for order {OrderId}", orderId);
			return false;
		}
	}

	public async Task<bool> SaveCommentAsync(Guid orderId, OrderCommentViewModel comment)
	{
		try
		{
			EnsureAuthorization();

			Console.WriteLine($"SaveCommentAsync orderId:{orderId}");
			HttpResponseMessage response;
			if (comment.IsNew)
			{
				// POST /api/orders/{orderId}/comments
				response = await httpClient.PostAsJsonAsync(
					$"{BaseUrl}/orders/{orderId}/comments",
					new AddCommentRequestDto { Content = comment.Content, UserId =  comment.UserId});

				return response.IsSuccessStatusCode;
			}
			else
			{
				return await UpdateCommentAsync(orderId, comment);
			}

		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error saving comment for order {OrderId}", orderId);
			return false;
		}
	}

	public async Task<bool> UpdateCommentAsync(Guid orderId, OrderCommentViewModel comment)
	{
		try
		{
			EnsureAuthorization();

			Console.WriteLine($"SaveCommentAsync orderId:{orderId}");
			HttpResponseMessage response;

			// PUT /api/orders/{orderId}/comments/{commentId}
			response = await httpClient.PutAsJsonAsync(
				$"{BaseUrl}/orders/{orderId}/comments/{comment.Id}",
				new { content = comment.Content });

			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error saving comment for order {OrderId}", orderId);
			return false;
		}
	}

	public async Task<bool> DeleteCommentAsync(Guid orderId, Guid commentId)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.DeleteAsync(
				$"{BaseUrl}/orders/{orderId}/comments/{commentId}");
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error deleting comment {CommentId}", commentId);
			return false;
		}
	}

	public async Task<List<WorkplaceDto>> GetWorkplacesAsync(string? type = null)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/workplaces";
			if (!string.IsNullOrEmpty(type))
				url += $"?type={type}";

			logger.LogInformation("GetWorkplacesAsync: {url}", url);

			return await httpClient.GetFromJsonAsync<List<WorkplaceDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching workplaces");
			return [];
		}
	}

	public async Task<WorkplaceStatsDto?> GetWorkplaceStatsAsync(Guid workplaceId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/workplaces/{workplaceId}/stats";

			logger.LogInformation("GetWorkplaceStatsAsync: {url}", url);

			return await httpClient.GetFromJsonAsync<WorkplaceStatsDto>(url);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching stats for workplace {Id}", workplaceId);
			return null;
		}
	}

	public async Task<List<BlockedOrderDto>> GetWorkplaceBlocksAsync(Guid workplaceId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/workplaces/{workplaceId}/blocks";

			logger.LogInformation("GetWorkplaceBlocksAsync: {url}", url);

			return await httpClient.GetFromJsonAsync<List<BlockedOrderDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching blocks for workplace {Id}", workplaceId);
			return [];
		}
	}

	public async Task<List<WorkplaceHistoryDto>> GetWorkplaceHistoryAsync(
		Guid workplaceId, DateTime from, DateTime to, int limit = 1000)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/workplaces/{workplaceId}/history?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&limit={limit}";

			logger.LogInformation("GetWorkplaceHistoryAsync: {url}", url);

			return await httpClient.GetFromJsonAsync<List<WorkplaceHistoryDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching history for workplace {Id}", workplaceId);
			return [];
		}
	}

	public async Task<bool> UpdateOrderTraceAsync<T>(Guid orderId, List<T> updates)
	{
		try
		{
			EnsureAuthorization();

			var body = new { workplaces = updates };
			var response = await httpClient.PutAsJsonAsync(
				$"{BaseUrl}/traces/{orderId}/workplace", body);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error updating trace for order {Id}", orderId);
			return false;
		}
	}

	public async Task<bool> UpdateOrderTraceAsync(Guid productionOrderId, Guid workplaceId, Guid? userId, string status, string? notes = null)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/traces/{productionOrderId}/workplace/{workplaceId}";
			var body = new SetFootprintStatusRequestDto { Status = status, UserId = userId, Notes = notes };
			//var body = new {status};

			var response = await httpClient.PutAsJsonAsync(url, body);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error updating trace for order {OrderId}, workplace {WorkplaceId}", productionOrderId, workplaceId);
			return false;
		}
	}

	/// <summary>
	/// Рассчитывает дату готовности заказа с учетом производственного календаря.
	/// </summary>
	public async Task<DateTime?> CalculateReadyDateAsync(DateTime startDate, int workingDays)
	{
		if (workingDays <= 0)
		{
			return null;
		}

		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/ProductionCalendar/calculate";

			var body = new
			{
				startDate = startDate.ToString("yyyy-MM-dd"),
				workingDays = workingDays
			};

			var response = await httpClient.PostAsJsonAsync(url, body);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				throw new Exception($"Ошибка расчета даты: {error}");
			}

			var result = await response.Content.ReadFromJsonAsync<CalculateReadyDateDto>();

			return result?.EndDate;

		}
		catch (Exception ex)
		{
			throw new Exception($"Не удалось рассчитать дату готовности: {ex.Message}");
		}
	}

	public async Task<bool> SetOrderCompleteAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsync($"{BaseUrl}/orders/{orderId}/complete", null);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error completing order {Id}", orderId);
			return false;
		}
	}

	public async Task<bool> SetOrderDepartureAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsync($"{BaseUrl}/orders/{orderId}/departure", null);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error departing order {Id}", orderId);
			return false;
		}
	}

	public async Task<OrderCommercialDto?> GetCommerceAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/sales/orders/{orderId}/commercial";
			return await httpClient.GetFromJsonAsync<OrderCommercialDto>(url);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching commerce data for order {Id}", orderId);
			return null;
		}
	}

	public async Task<OrderCommercialDto?> UpdateOrderCommercialAsync(Guid orderId, OrderCommercialRequestDto dto)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/sales/orders/{orderId}/commercial";
			var response = await httpClient.PutAsJsonAsync(url, dto);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				logger.LogWarning("Update order commercial failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<OrderCommercialDto>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error updating commerce data for order {Id}", orderId);
			return null;
		}
	}

	public async Task<bool> DeleteOrderAsync(Guid orderId)
	{
		EnsureAuthorization();

		var response = await httpClient.DeleteAsync($"{BaseUrl}/orders/{orderId}");
		return response.IsSuccessStatusCode;
	}

	public async Task<ProductionOrderExportDto?> GetOrderForEditAsync(Guid orderId)
	{
		EnsureAuthorization();

		return await httpClient.GetFromJsonAsync<ProductionOrderExportDto>($"{BaseUrl}/orders/{orderId}/edit");
	}

	public async Task<bool> UpdateOrderAsync(Guid orderId, ProductionOrderExportDto dto)
	{
		EnsureAuthorization();

		var response = await httpClient.PutAsJsonAsync($"{BaseUrl}/orders/{orderId}", dto);
		return response.IsSuccessStatusCode;
	}

	public async Task<List<WorkplaceOrderDto>> GetActiveAndPendingOrdersAsync(Guid workplaceId)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/workplaces/{workplaceId}/in-work";
			return await httpClient.GetFromJsonAsync<List<WorkplaceOrderDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching orders for workplace {Id}", workplaceId);
			return [];
		}
	}

	public async Task<FilterFacetsResponseDto?> GetFilterFacetsAsync<T>(
	FilterFacetsRequestDto request)
	{
		try
		{
			var url = $"{BaseUrl}/orders/facets";
			var response = await httpClient.PostAsJsonAsync(url, request);

			if (!response.IsSuccessStatusCode) return null;

			return await response.Content.ReadFromJsonAsync<FilterFacetsResponseDto>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching filter facets");
			return null;
		}
	}

	public async Task<FilterFacetsResponseDto?> GetFilterFacetsAsync<TDto>(string endpoint, FilterFacetsRequestDto request)
		//List<string> fields, List<FilterCondition>? appliedFilters = null)
	{
		//await EnsureAuthorization();

		//var request = new FilterFacetsRequestDto
		//{
		//	Fields = fields,
		//	AppliedFilters = appliedFilters
		//};

		var url = $"{BaseUrl}/{endpoint}/facets";
		var response = await httpClient.PostAsJsonAsync(url, request);

		if (!response.IsSuccessStatusCode)
			return null;

		return await response.Content.ReadFromJsonAsync<FilterFacetsResponseDto>();
			//   ?? new FilterFacetsResponseDto();
	}

	public async Task<List<SupplyItemHistoryDto>> GetSupplyItemHistoryAsync(Guid supplyItemId)
	{
		try
		{
			EnsureAuthorization();
			var url = $"{BaseUrl}/supply-items/{supplyItemId}/history";
			return await httpClient.GetFromJsonAsync<List<SupplyItemHistoryDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching history for supply item {Id}", supplyItemId);
			return [];
		}
	}

	public async Task<List<T>> GetNewOrdersAsync<T>(string endpoint)
	{
		try
		{
			EnsureAuthorization();
			// endpoint для новых заказов
			var url = $"{BaseUrl}/{endpoint}/new";
			return await httpClient.GetFromJsonAsync<List<T>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching new orders");
			return [];
		}
	}

	public async Task<List<NotificationGroupDto<T>>> GetOrderNotificationsAsync<T>(string endpoint)
	{
		try
		{
			EnsureAuthorization();
			//var url = $"{BaseUrl}/notifications/orders"; // или ваш endpoint
			var url = $"{BaseUrl}/{endpoint}/new";
			return await httpClient.GetFromJsonAsync<List<NotificationGroupDto<T>>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching notifications");
			return [];
		}
	}

	public async Task<bool> MarkOrderNotificationsAsReadAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();
			var url = $"{BaseUrl}/notifications/orders/{orderId}/read";
			var response = await httpClient.PostAsync(url, null);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error marking order {Id} as read", orderId);
			return false;
		}
	}

	public async Task<bool> MarkAllOrdersNotificationsAsReadAsync()
	{
		try
		{
			EnsureAuthorization();
			// Предполагаем, что на сервере есть такой endpoint. 
			// Если нет — нужно создать, либо дергать в цикле для каждого заказа.
			var url = $"{BaseUrl}/notifications/orders/read-all";
			var response = await httpClient.PostAsync(url, null);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error marking all orders as read");
			return false;
		}
	}

	/// <summary>
	/// Пометить группу уведомлений (по коду события) как прочитанную
	/// </summary>
	public async Task<bool> MarkNotificationsReadByEventAsync(string eventCode)
	{
		try
		{
			EnsureAuthorization();
			var url = $"{BaseUrl}/notifications/orders/read-by-event/{Uri.EscapeDataString(eventCode)}";
			var response = await httpClient.PostAsync(url, null);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error marking notifications as read for event {EventCode}", eventCode);
			return false;
		}
	}

	/// <summary>
	/// Логи операций по заказу (START/COMPLETE на участках).
	/// identifier — Guid заказа или номер заказа.
	/// </summary>
	public async Task<List<OrderOperationLogDto>> GetOrderOperationLogsAsync(string identifier)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/{Uri.EscapeDataString(identifier)}/operation-logs";
			return await httpClient.GetFromJsonAsync<List<OrderOperationLogDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching operation logs for order {Identifier}", identifier);
			return [];
		}
	}

	public async Task<List<CustomerDto>> GetCustomersAsync(string? search = null)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/sales/customers";
			if (!string.IsNullOrWhiteSpace(search))
				url += $"?search={Uri.EscapeDataString(search)}";

			return await httpClient.GetFromJsonAsync<List<CustomerDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching customers");
			return [];
		}
	}

	public async Task<List<SalesManagerDto>> GetManagersAsync(string? search = null)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/users/managers";
			if (!string.IsNullOrWhiteSpace(search))
				url += $"?search={Uri.EscapeDataString(search)}";

			return await httpClient.GetFromJsonAsync<List<SalesManagerDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching managers");
			return [];
		}
	}

	public async Task<List<SalesManagerDto>> SearchUsersAsync(string? search = null)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/users/search";
			if (!string.IsNullOrWhiteSpace(search))
				url += $"?search={Uri.EscapeDataString(search)}";

			return await httpClient.GetFromJsonAsync<List<SalesManagerDto>>(url) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error searching users");
			return [];
		}
	}

	// ====== Favorites ======

	/// <summary>
	/// Избранные заказы текущего пользователя.
	/// </summary>
	public async Task<List<T>> GetFavoriteOrdersAsync<T>(string endpoint)
	{
		try
		{
			EnsureAuthorization();
			
			var url = $"{BaseUrl}/{endpoint}/favorites";
			
			return await httpClient.GetFromJsonAsync<List<T>>(url, jsonOptions) ?? [];
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching favorite orders");
			return [];
		}
	}
	/// <summary>
	/// Добавить заказ в избранное. Idempotent.
	/// </summary>
	public async Task<bool> AddFavoriteAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsync(
				$"{BaseUrl}/orders/{orderId}/favorite", null);
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error adding favorite for order {OrderId}", orderId);
			return false;
		}
	}

	/// <summary>
	/// Убрать заказ из избранного. Idempotent.
	/// </summary>
	public async Task<bool> RemoveFavoriteAsync(Guid orderId)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.DeleteAsync(
				$"{BaseUrl}/orders/{orderId}/favorite");
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error removing favorite for order {OrderId}", orderId);
			return false;
		}
	}

	// ====== Lumber Calculations (задания на брус) ======

	/// <summary>
	/// Создать задание на брус (документ + позиции + связи с заказами).
	/// </summary>
	public async Task<LumberCalculationDto?> CreateLumberCalculationAsync(CreateLumberCalculationRequestDto request)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsJsonAsync(
				$"{BaseUrl}/orders/lumber-calculations", request);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				logger.LogWarning("CreateLumberCalculation failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<LumberCalculationDto>(jsonOptions);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error creating lumber calculation");
			return null;
		}
	}

	/// <summary>
	/// Список заданий на брус (с пагинацией).
	/// </summary>
	public async Task<PaginatedResponse<LumberCalculationListItemDto>> GetLumberCalculationsAsync(
		int page = 1, int limit = 20)
	{
		try
		{
			EnsureAuthorization();

			var url = $"{BaseUrl}/orders/lumber-calculations?page={page}&limit={limit}";
			return await httpClient.GetFromJsonAsync<PaginatedResponse<LumberCalculationListItemDto>>(url, jsonOptions)
				?? new PaginatedResponse<LumberCalculationListItemDto>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching lumber calculations");
			return new PaginatedResponse<LumberCalculationListItemDto>();
		}
	}

	/// <summary>
	/// Задание на брус по Id (с позициями).
	/// </summary>
	public async Task<LumberCalculationDto?> GetLumberCalculationAsync(Guid id)
	{
		try
		{
			EnsureAuthorization();

			return await httpClient.GetFromJsonAsync<LumberCalculationDto>(
				$"{BaseUrl}/orders/lumber-calculations/{id}", jsonOptions);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error fetching lumber calculation {Id}", id);
			return null;
		}
	}

	/// <summary>
	/// Удалить задание на брус.
	/// </summary>
	public async Task<bool> DeleteLumberCalculationAsync(Guid id)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.DeleteAsync($"{BaseUrl}/orders/lumber-calculations/{id}");
			return response.IsSuccessStatusCode;
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error deleting lumber calculation {Id}", id);
			return false;
		}
	}

	// ====== Glazing (проверка стеклопакетов) ======

	/// <summary>
	/// Проверить стеклопакет по формуле + габаритам.
	/// </summary>
	public async Task<ValidateResponse?> ValidateGlazingAsync(ValidateRequest request)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsJsonAsync(
				$"{BaseUrl}/glazing/validate", request);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				logger.LogWarning("Glazing validate failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<ValidateResponse>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error validating glazing");
			return null;
		}
	}

	/// <summary>
	/// Получить рекомендации по минимальным формулам для габаритов.
	/// </summary>
	public async Task<RecommendResponse?> RecommendGlazingAsync(RecommendRequest request)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsJsonAsync(
				$"{BaseUrl}/glazing/recommend", request);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				logger.LogWarning("Glazing recommend failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<RecommendResponse>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error recommending glazing");
			return null;
		}
	}

	/// <summary>
	/// Максимальные габариты стеклопакета по формуле.
	/// </summary>
	public async Task<MaxDimensionsResponse?> GetGlazingMaxDimensionsAsync(MaxDimensionsRequest request)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsJsonAsync(
				$"{BaseUrl}/glazing/max-dimensions", request);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				logger.LogWarning("Glazing max-dimensions failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<MaxDimensionsResponse>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error getting glazing max dimensions");
			return null;
		}
	}

	/// <summary>
	/// Минимальные толщины стекол и рамки по размерам.
	/// </summary>
	public async Task<MinSpecsResponse?> GetGlazingMinSpecsAsync(MinSpecsRequest request)
	{
		try
		{
			EnsureAuthorization();

			var response = await httpClient.PostAsJsonAsync(
				$"{BaseUrl}/glazing/min-specs", request);

			if (!response.IsSuccessStatusCode)
			{
				var error = await response.Content.ReadAsStringAsync();
				logger.LogWarning("Glazing min-specs failed: {Status} {Error}", response.StatusCode, error);
				return null;
			}

			return await response.Content.ReadFromJsonAsync<MinSpecsResponse>();
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Error getting glazing min specs");
			return null;
		}
	}
}