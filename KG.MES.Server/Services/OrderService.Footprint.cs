using KG.MES.Server.Extensions;
using KG.MES.Server.Hubs;
using KG.MES.Shared.Constants;
using KG.MES.Shared.Model.Enums;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace KG.MES.Server.Services;

public partial class OrderService
{
	public async Task<List<WorkplaceOrderDto>> GetActiveOrdersForWorkplaceAsync(Guid workplaceId)
	{
		var activeOrders = await context.OrderFootprints
			.Where(fp => fp.WorkplaceId == workplaceId && fp.Status == OrderStatus.WorkplaceStatus.Active)
			.Join(context.ProductionOrders, fp => fp.ProductionOrderId, po => po.Id, (fp, po) => new { fp, po })
			.Join(context.Orders, x => x.po.OrderId, o => o.Id, (x, o) => new WorkplaceOrderDto
			{
				ProductionOrderId = x.fp.ProductionOrderId,
				WorkplaceId = x.fp.WorkplaceId,
				Status = x.fp.Status,
				OrderId = o.Id,
				OrderNumber = o.OrderNumber,
				WindowCount = o.WindowCount,
				WindowArea = o.WindowArea,
				PlateCount = o.PlateCount,
				PlateArea = o.PlateArea,
				BuckCount = o.BuckCount,
				BuckArea = o.BuckArea,
				ReadyDate = o.ReadyDate,
				IsEconom = o.IsEconom,
				IsClaim = o.IsClaim,
				IsOnlyPaid = o.IsOnlyPaid,
				WorkplaceOrderStatus = x.fp.Status,
				FromJoinery = x.fp.Status == "joinery",
				Name = o.OrderNumber
			})
			.ToListAsync();

		return activeOrders;
	}

	public async Task<List<WorkplaceOrderDto>> GetPendingOrdersForWorkplaceAsync(Guid workplaceId)
	{
		var isStart = await OrderServiceHelper.IsStartWorkplaceAsync(context, workplaceId);

		if (isStart)
		{
			var noneId = await OrderServiceHelper.GetNoneWorkplaceIdAsync(context);

			var newOrders = await context.ProductionOrders
				.Where(po => po.CurrentWorkplaceId == noneId)
				.Join(context.Orders.Where(o => !o.IsOnlyPaid), po => po.OrderId, o => o.Id, (po, o) => new WorkplaceOrderDto
				{
					ProductionOrderId = po.Id,
					WorkplaceId = workplaceId,
					Status = OrderStatus.WorkplaceStatus.Pending,
					OrderId = o.Id,
					OrderNumber = o.OrderNumber,
					WindowCount = o.WindowCount,
					WindowArea = o.WindowArea,
					PlateCount = o.PlateCount,
					PlateArea = o.PlateArea,
					BuckCount = o.BuckCount,
					BuckArea = o.BuckArea,
					ReadyDate = o.ReadyDate,
					IsEconom = o.IsEconom,
					IsClaim = o.IsClaim,
					IsOnlyPaid = o.IsOnlyPaid,
					WorkplaceOrderStatus = OrderStatus.WorkplaceStatus.Pending,
					FromJoinery = false,
					Name = o.OrderNumber
				})
				.ToListAsync();

			return newOrders;
		}

		var pendingOrders = await context.OrderFootprints
			.Where(fp => fp.WorkplaceId == workplaceId &&
						(fp.Status == OrderStatus.WorkplaceStatus.Pending ||
						 fp.Status == OrderStatus.WorkplaceStatus.Joinery))
			.Join(context.ProductionOrders, fp => fp.ProductionOrderId, po => po.Id, (fp, po) => new { fp, po })
			.Join(context.Orders.Where(o => !o.IsOnlyPaid), x => x.po.OrderId, o => o.Id, (x, o) => new WorkplaceOrderDto
			{
				ProductionOrderId = x.fp.ProductionOrderId,
				WorkplaceId = x.fp.WorkplaceId,
				Status = x.fp.Status,
				OrderId = o.Id,
				OrderNumber = o.OrderNumber,
				WindowCount = o.WindowCount,
				WindowArea = o.WindowArea,
				PlateCount = o.PlateCount,
				PlateArea = o.PlateArea,
				ReadyDate = o.ReadyDate,
				IsEconom = o.IsEconom,
				IsClaim = o.IsClaim,
				IsOnlyPaid = o.IsOnlyPaid,
				WorkplaceOrderStatus = x.fp.Status,
				FromJoinery = x.fp.Status == "joinery",
				Name = x.fp.Status == "joinery" ? $"🪚 {o.OrderNumber}" : o.OrderNumber
			})
			.ToListAsync();

		return pendingOrders;
	}


	public async Task<List<WorkplaceOrderDto>> GetActiveAndPendingOrdersForWorkplaceAsync(Guid workplaceId)
	{
		var isStart = await OrderServiceHelper.IsStartWorkplaceAsync(context, workplaceId);
		var isJoinery = await OrderServiceHelper.IsJoineryWorkplaceAsync(context, workplaceId);
		var result = new List<WorkplaceOrderDto>();

		if (isStart)
		{
			var noneId = await OrderServiceHelper.GetNoneWorkplaceIdAsync(context);

			var newOrders = await context.ProductionOrders
				.Where(po => po.CurrentWorkplaceId == noneId)
				.Join(context.Orders.Where(o => !o.IsOnlyPaid), po => po.OrderId, o => o.Id, (po, o) => new WorkplaceOrderDto
				{
					ProductionOrderId = po.Id,
					WorkplaceId = workplaceId,
					Status = OrderStatus.WorkplaceStatus.Pending,
					OrderId = o.Id,
					OrderNumber = o.OrderNumber,
					WindowCount = o.WindowCount,
					WindowArea = o.WindowArea,
					PlateCount = o.PlateCount,
					PlateArea = o.PlateArea,
					BuckCount = o.BuckCount,
					BuckArea = o.BuckArea,
					ReadyDate = o.ReadyDate,
					IsEconom = o.IsEconom,
					IsClaim = o.IsClaim,
					IsOnlyPaid = o.IsOnlyPaid,
					WorkplaceOrderStatus = OrderStatus.WorkplaceStatus.Pending,
					FromJoinery = false,
					Name = o.OrderNumber
				})
				.ToListAsync();

			result.AddRange(newOrders);
		}

		if(!isJoinery)
		{
			result.RemoveAll(x => x.WindowCount == 0 && x.PlateCount > 0);
			result.RemoveAll(x => x.IsEconom);
		}

		var allOrders = await context.OrderFootprints
			.Where(fp => fp.WorkplaceId == workplaceId &&
						(fp.Status == OrderStatus.WorkplaceStatus.Pending ||
						 fp.Status == OrderStatus.WorkplaceStatus.Joinery ||
						 fp.Status == OrderStatus.WorkplaceStatus.Active))
			.Join(context.ProductionOrders, fp => fp.ProductionOrderId, po => po.Id, (fp, po) => new { fp, po })
			.Join(context.Orders.Where(o => !o.IsOnlyPaid), x => x.po.OrderId, o => o.Id, (x, o) => new WorkplaceOrderDto
			{
				ProductionOrderId = x.fp.ProductionOrderId,
				WorkplaceId = x.fp.WorkplaceId,
				Status = x.fp.Status,
				OrderId = o.Id,
				OrderNumber = o.OrderNumber,
				WindowCount = o.WindowCount,
				WindowArea = o.WindowArea,
				PlateCount = o.PlateCount,
				PlateArea = o.PlateArea,
				BuckCount = o.BuckCount,
				BuckArea = o.BuckArea,
				ReadyDate = o.ReadyDate,
				IsEconom = o.IsEconom,
				IsClaim = o.IsClaim,
				IsOnlyPaid = o.IsOnlyPaid,
				WorkplaceOrderStatus = x.fp.Status,
				FromJoinery = x.fp.Status == "joinery",
				Name = x.fp.Status == "joinery" ? $"🪚 {o.OrderNumber}" : o.OrderNumber
			})
			.ToListAsync();

		result.AddRange(allOrders);

		// Получаем блокировки для этого участка
		var blocks = await context.OrderBlocks
			.Where(b => b.WorkplaceId == workplaceId && b.ResolvedAt == null)
			.ToListAsync();

		// Получаем атрибуты
		var attributesMap = await orderAttributeService.GetAttributesForWorkplace(workplaceId, result);

		// Обогащаем каждый заказ
		foreach (var order in result)
		{
			var orderBlocks = blocks.Where(b => b.ProductionOrderId == order.ProductionOrderId).ToList();
			order.IsBlocked = orderBlocks.Count > 0;
			order.Blocks = orderBlocks.Select(b => new OrderBlockDto
			{
				Id = b.Id,
				Reason = b.Reason,
				BlockedAt = b.BlockedAt.ToProductionTime(),
				UserId = b.UserId
			}).ToList();

			if (attributesMap.TryGetValue(order.ProductionOrderId, out var attrs))
			{
				order.Attributes = attrs;
			}
			else
			{
				order.Attributes = new List<OrderAttributeDto>();
			}
		}

		return result;
	}

	public async Task<SetFootprintResultDto> SetOrderFootprintStatusAsync(
		Guid productionOrderId, Guid workplaceId, string status, Guid? userId, string notes)
	{
		using var transaction = await context.Database.BeginTransactionAsync();

		try
		{
			var hasExisting = await context.OrderFootprints
				.AnyAsync(fp => fp.ProductionOrderId == productionOrderId);

			string? oldStatus = null;

			if (!hasExisting)
			{
				await BuildFullPathAsync(productionOrderId, workplaceId);
			}
			else
			{
				await UpdateStatusAsync(productionOrderId, workplaceId, status, true);

				await ActivateNextWorkplacesAsync(productionOrderId, workplaceId);
				await ActivateParallelWorkplacesAsync(productionOrderId, workplaceId);

			}

			await SetProductionOrderCurrentWorkplaceAsync(productionOrderId, workplaceId);

			var productionOrder = await context.ProductionOrders
				.Include(po => po.CurrentWorkplace)
				.FirstOrDefaultAsync(po => po.Id == productionOrderId);

			var workplace = await context.Workplaces
				.FirstOrDefaultAsync(w => w.Id == workplaceId);

			if (productionOrder!= null && workplace?.Code == WorkplaceCodes.Packing && status == OrderStatus.WorkplaceStatus.Completed)
			{
				await SetOrderCompleteAsync(productionOrder.OrderId, null, null);
			}

			await context.SaveChangesAsync();

			if (true || userId.HasValue) //TODO Убрать TRUE после внедрения аутентификации/авторизации
			{
				var operationLog = new OperationLog
				{
					Id = Guid.NewGuid(),
					ProductionOrderId = productionOrderId,
					WorkplaceId = workplaceId,
					UserId = userId,
					OperationType = status,
					OperationTime = DateTime.UtcNow,
					Notes = $"Статус изменён мастером. {notes}",
					Source = "API"
				};
				context.OperationLogs.Add(operationLog);
				await context.SaveChangesAsync();
			}

			await transaction.CommitAsync();

			return new SetFootprintResultDto
			{
				Success = true,
				Message = $"Status updated to '{status}'",
				OldStatus = oldStatus,
				IsNew = !hasExisting
			};
		}
		catch (Exception ex)
		{
			await transaction.RollbackAsync();
			logger.LogError(ex, "Error in SetOrderFootprintStatus");
			throw;
		}
	}

	private async Task BuildFullPathAsync(Guid productionOrderId, Guid startWorkplaceId)
	{
		var allWorkplaces = await context.Workplaces
			.Where(w => w.IsWorkplace)
			.Select(w => w.Id)
			.ToListAsync();

		foreach (var wpId in allWorkplaces)
		{
			var footprint = new OrderFootprint
			{
				Id = Guid.NewGuid(),
				ProductionOrderId = productionOrderId,
				WorkplaceId = wpId,
				Status = OrderStatus.WorkplaceStatus.Planned,
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = DateTime.UtcNow
			};

			context.OrderFootprints.Add(footprint);
		}

		await context.SaveChangesAsync();

		await UpdateStatusAsync(productionOrderId, startWorkplaceId, OrderStatus.WorkplaceStatus.Active);

		await ActivateNextWorkplacesAsync(productionOrderId, startWorkplaceId);
		await ActivateParallelWorkplacesAsync(productionOrderId, startWorkplaceId);

		// === NEW: публикуем событие "Заказ взят в работу" ===
		// BuildFullPathAsync вызывается ТОЛЬКО когда footprints ещё нет (hasExisting == false),
		// значит это всегда "первый запуск" заказа.
		var productionOrder = await context.ProductionOrders
			.FirstOrDefaultAsync(po => po.Id == productionOrderId);

		if (productionOrder != null)
		{
			await notificationService.PublishAsync(NotificationEventType.OrderStarted, productionOrder.OrderId);

			try
			{
				await SignalRHelper.OrderNotificationAvailable();
			}
			catch (Exception ex)
			{
				logger.LogWarning(ex, "Failed to send SignalR notification for OrderStarted");
			}
		}

	}

	private async Task ActivateNextWorkplacesAsync(Guid productionOrderId, Guid startedWorkplaceId)
	{
		var isJoinery = await OrderServiceHelper.IsJoineryWorkplaceAsync(context, startedWorkplaceId);
		var nextWorkplaces = await OrderServiceHelper.GetNextWorkplacesAsync(context, startedWorkplaceId);

		foreach (var workplaceId in nextWorkplaces)
		{
			var newStatus = isJoinery
				? OrderStatus.WorkplaceStatus.Joinery
				: OrderStatus.WorkplaceStatus.Pending;

			await UpdateStatusAsync(productionOrderId, workplaceId, newStatus);
		}
	}

	private async Task ActivateParallelWorkplacesAsync(Guid productionOrderId, Guid startedWorkplaceId)
	{
		var parallelWorkplaces = await OrderServiceHelper.GetParallelWorkplacesAsync(context, startedWorkplaceId);

		foreach (var workplaceId in parallelWorkplaces)
		{
			if (workplaceId == startedWorkplaceId)
				continue;

			await UpdateStatusAsync(productionOrderId, workplaceId, OrderStatus.WorkplaceStatus.Pending);
		}
	}

	private async Task UpdateStatusAsync(Guid productionOrderId, Guid workplaceId, string newStatus, bool canDowngrade = false)
	{
		var footprint = await context.OrderFootprints
			.FirstOrDefaultAsync(fp => fp.ProductionOrderId == productionOrderId && fp.WorkplaceId == workplaceId);

		if (footprint == null)
			return;

		var statusChanged = false;

		if (canDowngrade || OrderStatus.WorkplaceStatus.CanTransition(footprint.Status, newStatus))
		{
			footprint.Status = newStatus;
			footprint.UpdatedAt = DateTime.UtcNow;
			await context.SaveChangesAsync();
			
			statusChanged = true;
		}

		// === NEW: публикация участковых уведомлений ===
		if (statusChanged)
		{
			await TryPublishWorkplaceNotificationAsync(productionOrderId, workplaceId, newStatus);
		}

		// Публикую события в SignalR
		try
		{
			if (productionOrderId != Guid.Empty)
			{
				// 1. Оповещение для карточки заказа (обновятся открытые карточки)
				await SignalRHelper.OrderUpdated(productionOrderId, workplaceId, newStatus);

				// 2. Оповещение для рабочего места (обновятся списки в приложениях)
				await SignalRHelper.WorkplaceOrderUpdated(workplaceId, productionOrderId, newStatus);

				logger.LogInformation(
					"SignalR: order {OrderId}, workplace {WorkplaceId}, status → {NewStatus}",
					productionOrderId, workplaceId, newStatus);
			}
		}
		catch (Exception ex)
		{
			logger.LogWarning(ex, "Failed to send SignalR notification for status change");
		}

	}

	/// <summary>
	/// Публикует уведомление для (участок, статус), если есть правило.
	/// </summary>
	private async Task TryPublishWorkplaceNotificationAsync(
		Guid productionOrderId,
		Guid workplaceId,
		string newStatus)
	{
		// 1. Получаем код участка
		var workplaceCode = await context.Workplaces
			.Where(w => w.Id == workplaceId)
			.Select(w => w.Code)
			.FirstOrDefaultAsync();

		if (workplaceCode == null)
			return;

		// 2. Фабрика: (code, status) -> событие (или null)
		var eventType = WorkplaceNotificationRules.GetEvent(workplaceCode, newStatus);
		if (eventType == null)
			return;

		// 3. Получаем OrderId
		var orderId = await context.ProductionOrders
			.Where(po => po.Id == productionOrderId)
			.Select(po => (Guid?)po.OrderId)
			.FirstOrDefaultAsync();

		if (orderId == null)
			return;

		// 4. Публикуем
		await notificationService.PublishAsync(eventType.Value, orderId.Value);

		// 5. SignalR-пинг (в try/catch, как для OrderStarted)
		try
		{
			await SignalRHelper.OrderNotificationAvailable();
		}
		catch (Exception ex)
		{
			logger.LogWarning(ex, "Failed to send SignalR notification for {EventType}", eventType);
		}
	}
}