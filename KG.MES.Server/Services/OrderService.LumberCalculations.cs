using KG.MES.Server.Extensions;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace KG.MES.Server.Services;

public partial class OrderService
{
	/// <summary>
	/// Создаёт задание на брус: документ + позиции + связи с заказами.
	/// </summary>
	public async Task<LumberCalculationDto> CreateLumberCalculationAsync(
		CreateLumberCalculationRequestDto request,
		Guid? createdBy)
	{
		if (request.Items == null || request.Items.Count == 0)
			throw new ArgumentException("Список позиций пуст");

		using var transaction = await context.Database.BeginTransactionAsync();

		try
		{
			var calculation = new LumberCalculation
			{
				Id = Guid.NewGuid(),
				ProductionPeriodStart = request.ProductionPeriodStart,
				ProductionPeriodEnd = request.ProductionPeriodEnd,
				CreatedAt = DateTime.UtcNow,
				CreatedBy = createdBy
			};

			context.LumberCalculations.Add(calculation);
			await context.SaveChangesAsync();

			// Резолвим OrderNumber → Order.Id (для всех уникальных номеров)
			var allOrderNumbers = request.Items
				.SelectMany(i => i.OrderNumbers ?? [])
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.ToList();

			var ordersByNumber = await context.Orders
				.Where(o => allOrderNumbers.Contains(o.OrderNumber))
				.Select(o => new { o.Id, o.OrderNumber })
				.ToListAsync();

			var orderDict = ordersByNumber
				.GroupBy(o => o.OrderNumber, StringComparer.OrdinalIgnoreCase)
				.ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

			foreach (var itemDto in request.Items)
			{
				var item = new LumberCalculationItem
				{
					Id = Guid.NewGuid(),
					CalculationId = calculation.Id,
					SectionType = itemDto.SectionType,
					Name = itemDto.Name,
					Thickness = itemDto.Thickness,
					Width = itemDto.Width,
					HasGlazingBead = itemDto.HasGlazingBead,
					WoodType = itemDto.WoodType,
					IsSolidLamella = itemDto.IsSolidLamella,
					TotalQuantity = itemDto.TotalQuantity,
					Unit = itemDto.Unit
				};

				context.LumberCalculationItems.Add(item);

				foreach (var orderNumber in itemDto.OrderNumbers ?? [])
				{
					if (orderDict.TryGetValue(orderNumber, out var orderId))
					{
						context.LumberCalculationItemOrders.Add(new LumberCalculationItemOrder
						{
							ItemId = item.Id,
							OrderId = orderId
						});
					}
					// Если заказ не найден — пропускаем (связь не создаётся),
					// но позиция сохраняется (аудит через order_number в DTO-запросе)
				}
			}

			await context.SaveChangesAsync();
			await transaction.CommitAsync();

			return await GetLumberCalculationInternalAsync(calculation.Id)
				?? throw new InvalidOperationException("Созданное задание не найдено");
		}
		catch (Exception ex)
		{
			await transaction.RollbackAsync();
			logger.LogError(ex, "Error in CreateLumberCalculationAsync");
			throw;
		}
	}

	/// <summary>
	/// Возвращает задание с позициями и связанными заказами.
	/// </summary>
	public async Task<LumberCalculationDto?> GetLumberCalculationAsync(Guid id)
	{
		return await GetLumberCalculationInternalAsync(id);
	}

	/// <summary>
	/// Список заданий (без позиций, с агрегатами).
	/// </summary>
	public async Task<PaginatedResponse<LumberCalculationListItemDto>> GetLumberCalculationsAsync(
		int page, int limit)
	{
		var query = context.LumberCalculations.AsQueryable();

		var total = await query.CountAsync();

		var items = await query
			.OrderByDescending(c => c.CreatedAt)
			.Skip((page - 1) * limit)
			.Take(limit)
			.Select(c => new LumberCalculationListItemDto
			{
				Id = c.Id,
				ProductionPeriodStart = c.ProductionPeriodStart,
				ProductionPeriodEnd = c.ProductionPeriodEnd,
				CreatedAt = c.CreatedAt,
				CreatedBy = c.CreatedBy,
				CreatedByName = c.Creator != null ? c.Creator.Name : null,
				ItemsCount = c.Items != null ? c.Items.Count : 0,
				TotalQuantity = c.Items != null ? c.Items.Sum(i => i.TotalQuantity) : 0,
				OrdersCount = c.Items != null
					? c.Items.SelectMany(i => i.ItemOrders!).Select(io => io.OrderId).Distinct().Count()
					: 0
			})
			.ToListAsync();

			Console.WriteLine($"Items: {items.Count}");

		return new PaginatedResponse<LumberCalculationListItemDto>
		{
			Data = items,
			Pagination = new PaginationInfo
			{
				Page = page,
				Limit = limit,
				Total = total,
				Pages = (int)Math.Ceiling(total / (double)limit)
			}
		};
	}

	/// <summary>
	/// Удаляет задание. Позиции и связи удалятся каскадно (FK ON DELETE CASCADE).
	/// </summary>
	public async Task<bool> DeleteLumberCalculationAsync(Guid id)
	{
		var calc = await context.LumberCalculations
			.Include(c => c.Items!)
				.ThenInclude(i => i.ItemOrders)
			.FirstOrDefaultAsync(c => c.Id == id);

		if (calc == null)
			return false;

		context.LumberCalculations.Remove(calc);
		await context.SaveChangesAsync();
		return true;
	}
	
	/// <summary>
	/// Внутренний метод: загрузка задания с позициями и заказами.
	/// </summary>
	private async Task<LumberCalculationDto?> GetLumberCalculationInternalAsync(Guid id)
	{
		var calc = await context.LumberCalculations
			.Include(c => c.Creator)
			.Include(c => c.Items!)
				.ThenInclude(i => i.ItemOrders!)
					.ThenInclude(io => io.Order)
			.FirstOrDefaultAsync(c => c.Id == id);

		if (calc == null)
			return null;

		var items = calc.Items?.Select(i => new LumberCalculationItemDto
		{
			Id = i.Id,
			SectionType = i.SectionType,
			Name = i.Name,
			Thickness = i.Thickness,
			Width = i.Width,
			HasGlazingBead = i.HasGlazingBead,
			WoodType = i.WoodType,
			IsSolidLamella = i.IsSolidLamella,
			TotalQuantity = i.TotalQuantity,
			Unit = i.Unit,
			OrderIds = i.ItemOrders?.Select(io => io.OrderId).ToList() ?? [],
			OrderNumbers = i.ItemOrders?
				.Where(io => io.Order != null)
				.Select(io => io.Order!.OrderNumber)
				.OrderBy(n => n)
				.ToList() ?? []
		}).ToList() ?? [];

		return new LumberCalculationDto
		{
			Id = calc.Id,
			ProductionPeriodStart = calc.ProductionPeriodStart,
			ProductionPeriodEnd = calc.ProductionPeriodEnd,
			CreatedAt = calc.CreatedAt.ToProductionTime(),
			CreatedBy = calc.CreatedBy,
			CreatedByName = calc.Creator?.Name,
			Items = items
		};
	}
}