using KG.MES.Shared.Constants;
using KG.MES.Server.Data;
using KG.MES.Server.Extensions;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Linq.Expressions;
using System.Text.Json;
using KG.MES.Shared.Common.Extensions;
using KG.MES.Shared.Model.Enums;
using KG.MES.Server.Hubs;
using KG.MES.Server.Services.Interfaces;
using Microsoft.VisualBasic;

namespace KG.MES.Server.Services;

public partial class OrderService : IOrderService
{
	private readonly AppDbContext context;
	private readonly ILogger<OrderService> logger;
	private readonly OrderAttributeService orderAttributeService;
	private readonly NotificationService notificationService;


	public OrderService(AppDbContext context, ILogger<OrderService> logger, OrderAttributeService orderAttributeService, NotificationService notificationService)
	{
		this.context = context;
		this.logger = logger;
		this.orderAttributeService = orderAttributeService;
		this.notificationService = notificationService;
	}

	private IQueryable<OrderDetailDto> GetOrderByIdentifierQuery()
	{
		return context.Orders
			.Join(context.ProductionOrders, o => o.Id, po => po.OrderId, (o, po) => new { o, po })
			.Join(context.Workplaces, x => x.po.CurrentWorkplaceId, w => w.Id, (x, w) => new OrderDetailDto
			{
				Id = x.o.Id,
				OrderNumber = x.o.OrderNumber,
				ReadyDate = x.o.ReadyDate,
				WindowCount = x.o.WindowCount,
				WindowArea = x.o.WindowArea,
				PlateCount = x.o.PlateCount,
				PlateArea = x.o.PlateArea,
				BuckCount = x.o.BuckCount,
				BuckArea = x.o.BuckArea,
				IsEconom = x.o.IsEconom,
				IsClaim = x.o.IsClaim,
				IsOnlyPaid = x.o.IsOnlyPaid,
				CreatedAt = x.o.CreatedAt.ToProductionTime(),
				ProductionOrderId = x.po.Id,
				CurrentWorkplaceId = x.po.CurrentWorkplaceId,
				CurrentStatus = w.Name,
				Comment = x.po.Comment,
				Lumber = x.po.Lumber,
				GlazingBead = x.po.GlazingBead,
				IsTwoSidePaint = x.po.IsTwoSidePaint,
				Machine = x.po.Machine,
				IsLumberCalculationGenerated = context.LumberCalculationItemOrders
					.Any(l => l.OrderId == x.o.Id)
			});
	}

	// Основной метод GetOrdersAsync
	//public async Task<PaginatedResponse<OrderDto>> GetOrdersAsync(
	//	int page, int limit, string? sortBy, string? sortOrder, List<Guid>? workplaceIds, string? orderNumber, 
	//	Guid? currentUserId, Guid? currentRoleId, List<FilterCondition>? filters = null)
	//{
	//	var query = BuildBaseQuery();

	//	if (!string.IsNullOrEmpty(orderNumber))
	//	{
	//		//query = query.Where(o => EF.Functions.ILike(o.OrderNumber, $"%{orderNumber}%"));
	//		var lowerFilter = orderNumber.ToLower();
	//		query = query.Where(o => o.OrderNumber != null && o.OrderNumber.ToLower().Contains(lowerFilter));
	//	}

	//	if (
	//		//string.IsNullOrEmpty(orderNumber) &&
	//		workplaceIds != null && workplaceIds.Any())
	//	{
	//		query = query.Where(o => workplaceIds.Contains(o.CurrentWorkplaceId ?? Guid.Empty));
	//	}

	//	if (filters != null && filters.Any())
	//	{
	//		query = ApplyFilters(query, filters);
	//	}



	//	var total = await query.CountAsync();

	//	// Сортировка
	//	IOrderedQueryable<OrderDto> orderedQuery;

	//	orderedQuery = query.OrderByProperty(sortBy, sortOrder);

	//	//Пагинация
	//	var items = await orderedQuery
	//		.Skip((page - 1) * limit)
	//		.Take(limit)
	//		.ToListAsync();

	//	foreach (var item in items)
	//	{
	//		item.CreatedAt = item.CreatedAt.ToProductionTime();
	//	}

	//	var totals = await query
	//		.GroupBy(x => 1)
	//		.Select(g => new OrderTotalsDto
	//		{
	//			WindowCountTotal = g.Sum(x => x.WindowCount),
	//			WindowAreaTotal = g.Sum(x => x.WindowArea),
	//			PlateCountTotal = g.Sum(x => x.PlateCount),
	//			PlateAreaTotal = g.Sum(x => x.PlateArea)
	//		})
	//		.FirstOrDefaultAsync();

	//	// ✅ Помечаем новые заказы
	//	if (currentUserId.HasValue && currentRoleId.HasValue)
	//	{
	//		var orderIds = items.Select(i => i.Id).ToList();

	//		// Заказы, по которым есть непрочитанные уведомления
	//		var newOrderIds = await context.OrderNotifications
	//			.Where(n => orderIds.Contains(n.OrderId))
	//			.Where(n =>
	//			(n.RoleId == null && n.UserId == null) ||
	//			(n.RoleId != null && n.RoleId == currentRoleId) ||
	//			(n.RoleId == null && n.UserId != null && n.UserId == currentUserId))
	//			.Where(n => !context.OrderNotificationReads
	//				.Any(r => r.NotificationId == n.Id && r.UserId == currentUserId))
	//			.Select(n => n.OrderId)
	//			.Distinct()
	//			.ToListAsync();

	//		var newOrderSet = newOrderIds.ToHashSet();

	//		foreach (var item in items)
	//		{
	//			item.IsNew = newOrderSet.Contains(item.Id);
	//		}
	//	}


	//	return new PaginatedResponse<OrderDto>
	//	{
	//		Data = items,
	//		Pagination = new PaginationInfo
	//		{
	//			Page = page,
	//			Limit = limit,
	//			Total = total,
	//			Pages = (int)Math.Ceiling(total / (double)limit)
	//		},
	//		Sort = new SortInfo
	//		{
	//			By = sortBy ?? "ready_date",
	//			Order = sortOrder ?? "asc"
	//		},
	//		Totals = totals
	//	};
	//}

	public async Task<PaginatedResponse<OrderDto>> GetOrdersAsync(
	int page, int limit, string? sortBy, string? sortOrder,
	List<Guid>? workplaceIds, string? orderNumber,
	Guid? currentUserId, Guid? currentRoleId,
	List<FilterCondition>? filters = null)
	{
		// Базовый запрос
		var query = BuildBaseQuery();

		// Фильтры
		if (!string.IsNullOrEmpty(orderNumber))
		{
			var lowerFilter = orderNumber.ToLower();
			query = query.Where(o => o.OrderNumber != null && o.OrderNumber.ToLower().Contains(lowerFilter));
		}

		if (workplaceIds != null && workplaceIds.Any())
		{
			query = query.Where(o => workplaceIds.Contains(o.CurrentWorkplaceId ?? Guid.Empty));
		}

		if (filters != null && filters.Any())
		{
			query = ApplyFilters(query, filters);
		}

		// Общее количество (для пагинации)
		var total = await query.CountAsync();

		// Сортировка
		var orderedQuery = query.OrderByProperty(sortBy, sortOrder);

		// Пагинация
		var pagedQuery = orderedQuery
			.Skip((page - 1) * limit)
			.Take(limit);

		// Проекция с вычислением IsNew прямо в SQL
		var items = await pagedQuery
			.Select(o => new OrderDto
			{
				// --- Копируем все поля из OrderDto ---
				Id = o.Id,
				OrderNumber = o.OrderNumber,
				ReadyDate = o.ReadyDate,
				WindowCount = o.WindowCount,
				WindowArea = o.WindowArea,
				PlateCount = o.PlateCount,
				PlateArea = o.PlateArea,
				BuckCount = o.BuckCount,
				BuckArea = o.BuckArea,
				IsEconom = o.IsEconom,
				IsClaim = o.IsClaim,
				IsOnlyPaid = o.IsOnlyPaid,
				IsTwoSidePaint = o.IsTwoSidePaint,
				CreatedAt = o.CreatedAt,
				ProductionOrderId = o.ProductionOrderId,
				CurrentWorkplaceId = o.CurrentWorkplaceId,
				CurrentStatus = o.CurrentStatus,
				Machine = o.Machine,
				RtmDate = o.RtmDate,
				IsNew = currentUserId.HasValue && currentRoleId.HasValue
							? context.OrderNotifications
								.Where(n => n.OrderId == o.Id)
								.Where(n =>
									(n.RoleId == null && n.UserId == null) ||
									(n.RoleId != null && n.RoleId == currentRoleId) ||
									(n.RoleId == null && n.UserId != null && n.UserId == currentUserId))
								.Where(n => !context.OrderNotificationReads
												.Any(r => r.NotificationId == n.Id && r.UserId == currentUserId))
								.Any()
							: false,
				IsFavorite = currentUserId.HasValue
					? context.OrderFavorites
						.Any(f => f.OrderId == o.Id && f.UserId == currentUserId)
					: false,
				IsCompletedOnCurrentWorkplace = o.IsCompletedOnCurrentWorkplace,
				IsLumberCalculationGenerated = o.IsLumberCalculationGenerated
				//IsLumberCalculationGenerated = context.LumberCalculationItemOrders
				//	.Any(x => x.OrderId == o.Id)
			})
			.ToListAsync();

		// Конвертация времени
		foreach (var item in items)
		{
			item.CreatedAt = item.CreatedAt.ToProductionTime();
		}

		// Подсчет итогов (Totals)
		var totals = await query
			.GroupBy(x => 1)
			.Select(g => new OrderTotalsDto
			{
				WindowCountTotal = g.Sum(x => x.WindowCount),
				WindowAreaTotal = g.Sum(x => x.WindowArea),
				PlateCountTotal = g.Sum(x => x.PlateCount),
				PlateAreaTotal = g.Sum(x => x.PlateArea),
				BuckCountTotal = g.Sum(x => x.BuckCount),
				BuckAreaTotal = g.Sum(x => x.BuckArea)
			})
			.FirstOrDefaultAsync();

		return new PaginatedResponse<OrderDto>
		{
			Data = items,
			Pagination = new PaginationInfo
			{
				Page = page,
				Limit = limit,
				Total = total,
				Pages = (int)Math.Ceiling(total / (double)limit)
			},
			Sort = new SortInfo
			{
				By = sortBy ?? "ready_date",
				Order = sortOrder ?? "asc"
			},
			Totals = totals
		};
	}

	public async Task<SetOrderStatusResultDto> SetOrderStatusAsync(
		Guid orderId, string targetStatusName, Guid? userId, string? notes)
	{
		var status = await context.Workplaces
			.FirstOrDefaultAsync(w => w.Name == targetStatusName);

		if (status == null)
		{
			return new SetOrderStatusResultDto
			{
				Success = false,
				Message = $"Статус '{targetStatusName}' не найден в справочнике"
			};
		}

		var productionOrder = await context.ProductionOrders
			.FirstOrDefaultAsync(po => po.OrderId == orderId);

		if (productionOrder == null)
		{
			return new SetOrderStatusResultDto
			{
				Success = false,
				Message = $"Производственный заказ для OrderId '{orderId}' не найден"
			};
		}

		var oldWorkplaceId = productionOrder.CurrentWorkplaceId;
		productionOrder.CurrentWorkplaceId = status.Id;
		productionOrder.UpdatedAt = DateTime.UtcNow;

		var operationLog = new OperationLog
		{
			Id = Guid.NewGuid(),
			ProductionOrderId = productionOrder.Id,
			WorkplaceId = status.Id,
			UserId = userId,
			OperationType = "COMPLETE",
			OperationTime = DateTime.UtcNow,
			Notes = notes ?? $"Статус изменен на '{targetStatusName}'",
			Source = "SetOrderStatusAsync",
			CreatedAt = DateTime.UtcNow
		};

		context.OperationLogs.Add(operationLog);
		await context.SaveChangesAsync();

		if (targetStatusName == OrderStatus.CommonStatus.Complete)
		{
			await notificationService.PublishAsync(NotificationEventType.OrderReady, orderId);

			await SignalRHelper.OrderNotificationAvailable();

		}
		return new SetOrderStatusResultDto
		{
			Success = true,
			Message = $"Status updated to '{status.Name}'"
		};
	}

	// Публичный метод (для прямого вызова из контроллера)
	public async Task<SetOrderStatusResultDto> SetOrderCompleteAsync(Guid orderId, Guid? userId, string? notes)
	{
		using var transaction = await context.Database.BeginTransactionAsync();
		try
		{
			// Вызываем внутренний метод, где вся логика
			var result = await SetOrderCompleteInternalAsync(orderId, userId, notes);

			// Если бизнес-логика вернула ошибку — откатываем
			if (!result.Success)
			{
				await transaction.RollbackAsync();
				return result;
			}

			// Сохраняем всё, что накопилось в ChangeTracker
			await context.SaveChangesAsync();
			await transaction.CommitAsync();

			return result;
		}
		catch (Exception ex)
		{
			await transaction.RollbackAsync();
			logger.LogError(ex, "Error in SetOrderCompleteAsync");
			return new SetOrderStatusResultDto { Success = false, Message = ex.Message };
		}
	}

	internal async Task<SetOrderStatusResultDto> SetOrderCompleteInternalAsync(Guid orderId, Guid? userId, string? notes)
	{
		// 1. Меняем статус на "ГОТОВО" (через SetOrderStatusAsync, который тоже БЕЗ транзакции)
		var result = await SetOrderStatusAsync(orderId, OrderStatus.CommonStatus.Complete, userId, notes);

		if (!result.Success)
			return result; // Возвращаем ошибку, публичный метод сделает Rollback

		// 2. Ищем заказ для обновления футпринтов
		var order = await context.Orders
			.Include(o => o.ProductionOrder)
			.FirstOrDefaultAsync(o => o.Id == orderId);

		if (order?.ProductionOrder == null)
		{
			return new SetOrderStatusResultDto
			{
				Success = false,
				Message = "Производственный заказ не найден"
			};
		}

		// 3. Меняем все следы на completed
		var footprints = await context.OrderFootprints
			.Where(fp => fp.ProductionOrderId == order.ProductionOrder.Id)
			.Where(fp => fp.Status != OrderStatus.WorkplaceStatus.Completed)
			.ToListAsync();

		if (footprints.Any())
		{
			foreach (var footprint in footprints)
			{
				footprint.Status = OrderStatus.WorkplaceStatus.Completed;

				// Логируем операцию
				context.OperationLogs.Add(new OperationLog
				{
					Id = Guid.NewGuid(),
					ProductionOrderId = footprint.ProductionOrderId,
					WorkplaceId = footprint.WorkplaceId,
					UserId = userId,
					OperationType = "COMPLETE",
					OperationTime = DateTime.UtcNow,
					CreatedAt = DateTime.UtcNow,
					Notes = "Цикл производства завершен",
					Source = "Handle change by Order COMPLETE"
				});
			}
		}

		return new SetOrderStatusResultDto
		{
			Success = true,
			Message = "Заказ готов, следы завершены"
		};
	}
	
	public async Task<SetOrderStatusResultDto> SetOrderDepartureAsync(
		Guid orderId, Guid? userId, string? notes)
	{

		var orderExists = await context.Orders.AnyAsync(o => o.Id == orderId);
		if (!orderExists)
		{
			logger.LogWarning($"Order {orderId} not found");
			return new SetOrderStatusResultDto
			{
				Success = false,
				Message = $"Заказ {orderId} не найден"
			};
		}

		using var transaction = await context.Database.BeginTransactionAsync();

		try
		{
			var result = await SetOrderStatusAsync(orderId, OrderStatus.CommonStatus.Departure, userId, notes);

			if (!result.Success)
			{
				await transaction.RollbackAsync();
				return result;
			}
			// Удаляю следы заказа (footprint)

			var productionOrder = await context.ProductionOrders
				.FirstOrDefaultAsync(po => po.OrderId == orderId);

			var Order = await context.Orders
				.Include(o => o.ProductionOrder)
				.FirstOrDefaultAsync(o => o.Id == orderId);


			var footprints = await context.OrderFootprints
				.Where(fp => fp.ProductionOrderId == Order!.ProductionOrder!.Id)
				.ToListAsync();

			if (footprints.Any())
			{
				context.OrderFootprints.RemoveRange(footprints);
				await context.SaveChangesAsync();
			}

			await transaction.CommitAsync();

			return new SetOrderStatusResultDto
			{
				Success = true,
				Message = "Заказ отгружен, следы удалены"
			};
		}
		catch (Exception ex)
		{
			await transaction.RollbackAsync();
			logger.LogError(ex, "Error in SetOrderDepartureAsync");
			return new SetOrderStatusResultDto
			{
				Success = false,
				Message = ex.Message
			};
		}
	}

	// <summary>
	/// Обновляет CurrentWorkplaceId в production_orders на основе актуальных следов
	/// </summary>
	private async Task SetProductionOrderCurrentWorkplaceAsync(Guid productionOrderId, Guid workplaceId)
	{
		// Находим наиболее поздний участок со статусом active или completed
		// Берём последний по дате обновления или по уровню (если уровень есть)
		var latestFootprint = await context.OrderFootprints
			.Where(fp => fp.ProductionOrderId == productionOrderId)
			.Where(fp => fp.Status == OrderStatus.WorkplaceStatus.Active ||
						 fp.Status == OrderStatus.WorkplaceStatus.Completed)
			.Join(context.Workplaces, fp => fp.WorkplaceId, w => w.Id, (fp, w) => new { fp, w })
			.OrderByDescending(x => x.w.Level)  // ← по уровню
			.Select(x => x.fp)
			.FirstOrDefaultAsync();

		var productionOrder = await context.ProductionOrders
			.FirstOrDefaultAsync(po => po.Id == productionOrderId);

		if (productionOrder == null)
			return;

		// Если есть активный/завершённый след — обновляем
		if (latestFootprint != null)
		{
			productionOrder.CurrentWorkplaceId = latestFootprint.WorkplaceId;
			productionOrder.UpdatedAt = DateTime.UtcNow;
		}
		else
		{
			productionOrder.CurrentWorkplaceId = workplaceId;
			productionOrder.UpdatedAt = DateTime.UtcNow;
		}

		await context.SaveChangesAsync();
	}

	public async Task<FilterFacetsResponseDto> GetFilterFacetsAsync<TDto>(
		FilterFacetsRequestDto request)
		where TDto : class
	{
		// Тип TDto известен
		var dtoType = typeof(TDto);

		// Строим базовый query для конкретного типа
		var query = BuildBaseQuery<TDto>(request);

		var response = new FilterFacetsResponseDto();

		foreach (var fieldName in request.Fields)
		{
			Console.WriteLine($"Field name {fieldName}");
			
			var property = dtoType.GetProperty(
				fieldName,
				BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

			if (property == null)
			{
				response.Facets[fieldName] = new List<FacetValueDto>();
				continue;
			}

			var values = await GetDistinctValuesAsync(query, property);
			response.Facets[fieldName] = values;
		}

		return response;
	}

	//Вспомогательные методы

	public IQueryable<OrderDto> BuildBaseQueryOrderDto() => BuildBaseQuery();
	private IQueryable<OrderDto> BuildBaseQuery()
	{
		return context.Orders
			.Join(context.ProductionOrders, o => o.Id, po => po.OrderId, (o, po) => new { o, po })
			.Join(context.Workplaces, x => x.po.CurrentWorkplaceId, w => w.Id, (x, w) => new { x.o, x.po, w })
			.GroupJoin(context.OrderFootprints,
				x => new { ProductionOrderId = x.po.Id, WorkplaceId = x.po.CurrentWorkplaceId },
				fp => new { fp.ProductionOrderId, WorkplaceId = (Guid?)fp.WorkplaceId },
				(x, fps) => new { x.o, x.po, x.w, fps })
			.SelectMany(
				x => x.fps.DefaultIfEmpty(),
				(x, fp) => new OrderDto
				{
					Id = x.o.Id,
					OrderNumber = x.o.OrderNumber,
					ReadyDate = x.o.ReadyDate,
					WindowCount = x.o.WindowCount,
					WindowArea = x.o.WindowArea,
					PlateCount = x.o.PlateCount,
					PlateArea = x.o.PlateArea,
					BuckCount = x.o.BuckCount,
					BuckArea = x.o.BuckArea,
					IsEconom = x.o.IsEconom,
					IsClaim = x.o.IsClaim,
					IsOnlyPaid = x.o.IsOnlyPaid,
					IsTwoSidePaint = x.po.IsTwoSidePaint,
					CreatedAt = x.o.CreatedAt,
					ProductionOrderId = x.po.Id,
					CurrentWorkplaceId = x.po.CurrentWorkplaceId,
					CurrentStatus = x.w.Name,
					Machine = x.po.Machine,
					RtmDate = x.o.RtmDate,
					IsCompletedOnCurrentWorkplace = x.w.IsWorkplace && fp != null && fp.Status == "completed",
					IsLumberCalculationGenerated = x.w.Code == WorkplaceCodes.None && context.LumberCalculationItemOrders
					.Any(c => c.OrderId == x.o.Id)
				});
	}

	private IQueryable<TDto> BuildBaseQuery<TDto>(FilterFacetsRequestDto request)
	where TDto : class
	{
		// В зависимости от типа — свой базовый query
		if (typeof(TDto) == typeof(OrderDto))
		{
			return (IQueryable<TDto>)(object)BuildBaseQueryOrderDto();
		}
		else if (typeof(TDto) == typeof(SalesOrderDto))
		{
			return (IQueryable<TDto>)(object)BuildBaseQuerySalesDto();
		}
		else if (typeof(TDto) == typeof(OrderSupplyDto))
		{
			//return (IQueryable<TDto>)(object)BuildBaseQuerySupplyDto();
		}

		throw new NotSupportedException($"Тип {typeof(TDto).Name} не поддерживается для фасетов");
	}

	private IQueryable<OrderDto> ApplyFilters(
		IQueryable<OrderDto> query,
		List<FilterCondition> filters)
	{
		foreach (var filter in filters)
		{
			query = ApplySingleFilter(query, filter);
		}

		return query;
	}

	private IQueryable<OrderDto> ApplySingleFilter(
		IQueryable<OrderDto> query,
		FilterCondition filter)
	{
		try
		{
			if (string.IsNullOrEmpty(filter.Field))
				return query;

			// Проверяем, что поле существует в OrderListItemDto
			var property = typeof(OrderDto).GetProperty(
				filter.Field,
				BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

			if (property == null)
			{
				Console.WriteLine($"FilterProperty not found");
				return query;
			}

			Console.WriteLine("");
			Console.WriteLine("");
			Console.WriteLine($"FilterProperty {property.Name} :: type {property.PropertyType} :: value {filter.Value?.ToString()}");
			Console.WriteLine("");

			var parameter = Expression.Parameter(typeof(OrderDto), "x");
			var propertyAccess = Expression.MakeMemberAccess(parameter, property);

			// Определяем оператор
			var op = filter.Operator?.ToLower() ?? FilterOperators.Equal;
			Expression comparison = null!;

			Console.WriteLine($"FilterOperators {filter.Operator}");
			Console.WriteLine("");

			switch (op)
			{
				case FilterOperators.Equal:
					if (filter.Value != null)
					{
						var converted = Convert.ChangeType(filter.Value.ToString(), property.PropertyType);
						comparison = Expression.Equal(propertyAccess, Expression.Constant(converted));
					}
					break;

				case FilterOperators.Contains:
					if (property.PropertyType == typeof(string))
					{
						var strValue = filter.Value?.ToString();
						if (!string.IsNullOrEmpty(strValue))
						{
							var containsMethod = typeof(string).GetMethod("Contains", new[] { typeof(string) })!;
							comparison = Expression.Call(propertyAccess, containsMethod, Expression.Constant(strValue));
						}
					}
					break;

				case FilterOperators.In:
					if (filter.Values != null && filter.Values.Any())
					{
						// ✅ Создаем типизированный список List<T>
						var listType = typeof(List<>).MakeGenericType(property.PropertyType);
						var typedList = (System.Collections.IList)Activator.CreateInstance(listType)!;

						foreach (var v in filter.Values)
						{
							var converted = ConvertFilterValue(v, property.PropertyType);
							if (converted != null)
								typedList.Add(converted);
						}

						if (typedList.Count > 0)
						{
							// ✅ Получаем метод Enumerable.Contains<T>
							var containsMethod = typeof(Enumerable)
								.GetMethods()
								.First(m => m.Name == "Contains" && m.GetParameters().Length == 2)
								.MakeGenericMethod(property.PropertyType);

							// ✅ Передаем типизированный список
							var valuesList = Expression.Constant(typedList, listType);
							comparison = Expression.Call(containsMethod, valuesList, propertyAccess);
						}
					}
					break;

				case FilterOperators.GreaterThan:
					if (filter.Value != null)
					{
						var converted = Convert.ChangeType(filter.Value.ToString(), property.PropertyType);
						comparison = Expression.GreaterThan(propertyAccess, Expression.Constant(converted));
					}
					break;

				case FilterOperators.LessThan:
					if (filter.Value != null)
					{
						var converted = Convert.ChangeType(filter.Value.ToString(), property.PropertyType);
						comparison = Expression.LessThan(propertyAccess, Expression.Constant(converted));
					}
					break;

				case FilterOperators.GreaterThanOrEqual:
					if (filter.Value != null)
					{
						var converted = Convert.ChangeType(filter.Value.ToString(), property.PropertyType);
						comparison = Expression.GreaterThanOrEqual(propertyAccess, Expression.Constant(converted));
					}
					break;

				case FilterOperators.LessThanOrEqual:
					if (filter.Value != null)
					{
						var converted = Convert.ChangeType(filter.Value.ToString(), property.PropertyType);
						comparison = Expression.LessThanOrEqual(propertyAccess, Expression.Constant(converted));
					}
					break;

				case FilterOperators.IsNull:
					comparison = Expression.Equal(propertyAccess, Expression.Constant(null, property.PropertyType));
					break;

				case FilterOperators.IsNotNull:
					comparison = Expression.NotEqual(propertyAccess, Expression.Constant(null, property.PropertyType));
					break;

				default:
					return query;
				
			}

			if (comparison == null)
			{
				Console.WriteLine($"comparison is null!!!");
				return query;
			}

			var lambda = Expression.Lambda<Func<OrderDto, bool>>(comparison, parameter);

			Console.WriteLine($"lambda {lambda}");
			Console.WriteLine("");
			Console.WriteLine("");

			return query.Where(lambda);
		}
		catch (Exception e)
		{
			Console.WriteLine($"Exception message: {e}");
			throw;
		}
	}

	private object? ConvertFilterValue(object? value, Type targetType)
	{
		if (value == null)
			return null;

		// JsonElement
		if (value is JsonElement jsonElement)
		{
			return jsonElement.ValueKind switch
			{
				JsonValueKind.String => ConvertStringToType(jsonElement.GetString(), targetType),
				JsonValueKind.Number => ConvertNumberToType(jsonElement, targetType),
				JsonValueKind.True => true,
				JsonValueKind.False => false,
				JsonValueKind.Null => null,
				_ => jsonElement.ToString()
			};
		}

		if (targetType.IsInstanceOfType(value))
			return value;

		try
		{
			return Convert.ChangeType(value, targetType);
		}
		catch
		{
			return null;
		}
	}

	private object? ConvertStringToType(string? value, Type targetType)
	{
		if (value == null) return null;
		if (targetType == typeof(string)) return value;

		var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

		if (underlyingType == typeof(Guid))
			return Guid.TryParse(value, out var guid) ? guid : null;

		if (underlyingType == typeof(DateTime))
			return DateTime.TryParse(value, out var dt) ? dt : null;

		if (underlyingType == typeof(bool))
		{
			if (value == "Да") return true;
			if (value == "Нет") return false;
			return bool.TryParse(value, out var b) ? b : null;
		}

		try
		{
			return Convert.ChangeType(value, underlyingType);
		}
		catch
		{
			return null;
		}
	}

	private object? ConvertNumberToType(JsonElement element, Type targetType)
	{
		var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

		if (underlyingType == typeof(int)) return element.GetInt32();
		if (underlyingType == typeof(long)) return element.GetInt64();
		if (underlyingType == typeof(decimal)) return element.GetDecimal();
		if (underlyingType == typeof(double)) return element.GetDouble();
		if (underlyingType == typeof(float)) return element.GetSingle();

		return element.GetDecimal();
	}

	private async Task<List<FacetValueDto>> GetDistinctValuesAsync<TDto>(
		IQueryable<TDto> query,
		PropertyInfo property)
		where TDto : class
	{
		// ✅ Просто — грузим всё и делаем Distinct в памяти
		var allItems = await query.ToListAsync();

		return allItems
			.Select(item => property.GetValue(item))
			.Where(v => v != null)
			.Select(v => v switch
			{
				bool b => b ? "Да" : "Нет",
				_ => v?.ToString() ?? ""
			})
			.Distinct()
			.OrderBy(v => v)
			.Select(v => new FacetValueDto { Value = v })
			.ToList();
	}

	public async Task<List<NotificationGroupDto<OrderDto>>> GetNewOrdersAsync(
		Guid userId, Guid? roleId)
	{
		// 1. Получаем плоский список уведомлений
		var notifications = await notificationService.GetUnreadOrderNotificationsAsync(userId, roleId);

		if (!notifications.Any())
			return new List<NotificationGroupDto<OrderDto>>();

		// 2. Получаем заказы
		var orderIds = notifications.Select(n => n.OrderId).Distinct().ToList();
		var orders = await BuildBaseQuery().Where(o => orderIds.Contains(o.Id)).ToListAsync();
		var orderDict = orders.ToDictionary(o => o.Id);

		// 3. Группируем по (EventCode, Severity)
		var result = notifications
			.Where(n => orderDict.ContainsKey(n.OrderId))
			.GroupBy(n => new { n.EventCode, n.EventDescription, n.Severity, SeverityOrder = n.GetSeverityOrder() })
			.OrderBy(g => g.Key.SeverityOrder)
			.Select(g => new NotificationGroupDto<OrderDto>
			{
				EventCode = g.Key.EventCode,
				EventDescription = g.Key.EventDescription,
				Severity = g.Key.Severity,
				Items = g.Select(n => orderDict[n.OrderId]).ToList()
			})
			.ToList();

		return result;
	}

	/// <summary>
	/// Избранные заказы пользователя, свежие закладки сверху.
	/// </summary>
	public async Task<List<OrderDto>> GetFavoriteOrdersAsync(Guid userId)
	{
		// Получаем id заказов в избранном, отсортированные по времени добавления (desc)
		var favoriteOrderIds = await context.OrderFavorites
			.Where(f => f.UserId == userId)
			.OrderByDescending(f => f.CreatedAt)
			.Select(f => f.OrderId)
			.ToListAsync();

		if (favoriteOrderIds.Count == 0)
			return [];

		// Тянем заказы через базовый query (с JOIN'ами и IsNew)
		var orders = await BuildBaseQuery()
			.Where(o => favoriteOrderIds.Contains(o.Id))
			.ToListAsync();

		// Восстанавливаем порядок по favoriteOrderIds (SQL IN не сохраняет порядок)
		var orderDict = orders.ToDictionary(o => o.Id);
		var result = favoriteOrderIds
			.Where(id => orderDict.ContainsKey(id))
			.Select(id => orderDict[id])
			.ToList();

		// Помечаем IsFavorite = true (все они из избранного)
		foreach (var order in result)
			order.IsFavorite = true;

		// Отметка о включении заказа в задание на брус
		if (result.Count > 0)
		{
			var orderIds = result.Select(o => o.Id).ToList();
			var lumberGeneratedOrderIds = await context.LumberCalculationItemOrders
				.Where(x => orderIds.Contains(x.OrderId))
				.Select(x => x.OrderId)
				.Distinct()
				.ToListAsync();

			var lumberSet = lumberGeneratedOrderIds.ToHashSet();
			foreach (var order in result)
				order.IsLumberCalculationGenerated = lumberSet.Contains(order.Id);
		}

		// Конвертация времени
		foreach (var order in result)
			order.CreatedAt = order.CreatedAt.ToProductionTime();

		return result;
	}
}
