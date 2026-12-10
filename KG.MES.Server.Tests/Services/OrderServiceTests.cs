using FluentAssertions;
using KG.MES.Server.Data;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Services;
using KG.MES.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using KG.MES.Server.Services;

namespace KG.MES.Server.Tests.Services;

[Trait("Category", "Unit")]
public class OrderServiceTests : IDisposable
{
	private readonly AppDbContext _context;
	private readonly OrderService _service;
	private readonly Mock<ILogger<OrderService>> _loggerMock;
	private readonly OrderAttributeService _attributeService;

	private readonly NotificationService _notificationService;

	public OrderServiceTests()
	{
		var options = new DbContextOptionsBuilder<AppDbContext>()
			.UseInMemoryDatabase($"TestDb_{Guid.NewGuid():N}")
			.ConfigureWarnings(warnings =>
				warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)) // ← Добавлено!
			.Options;

		_context = new AppDbContext(options);

		_loggerMock = new Mock<ILogger<OrderService>>();
		_attributeService = new OrderAttributeService(_context, new Mock<ILogger<OrderAttributeService>>().Object);

		_notificationService = new NotificationService(_context, new Mock<ILogger<NotificationService>>().Object);

		_service = new OrderService(_context, _loggerMock.Object, _attributeService, _notificationService);
	}

	public void Dispose()
	{
		_context.Dispose();
	}

	[Fact]
	public async Task CreateOrderAsync_ShouldCreateOrderWithAllRelatedEntities()
	{
		// Arrange
		var noneId = Guid.NewGuid();
		var supplyType1 = new SupplyType { Id = Guid.NewGuid(), Name = "lumber", IsActive = true };
		var supplyType2 = new SupplyType { Id = Guid.NewGuid(), Name = "glass", IsActive = true };

		_context.Workplaces.Add(new Workplace
		{
			Id = noneId,
			Name = "none",
			Code = "NONE",
			IsWorkplace = false
		});
		_context.SupplyTypes.AddRange(supplyType1, supplyType2);
		await _context.SaveChangesAsync();

		var request = new OrderRequestDto
		{
			OrderNumber = "TEST-001",
			WindowCount = 5,
			WindowArea = 12.5m,
			PlateCount = 0,
			PlateArea = 0,
			IsEconom = false,
			IsClaim = false,
			IsOnlyPaid = false,
			Comment = "Test comment",
			Lumber = "Pine",
			Machine = "Conturex"
		};

		// Act
		var result = await _service.CreateOrderAsync(request);

		// Assert
		result.Success.Should().BeTrue();
		result.OrderId.Should().NotBeEmpty();
		result.ProductionOrderId.Should().NotBeEmpty();
		result.OrderSupplyId.Should().NotBeEmpty();
		result.SupplyItemIds.Should().HaveCount(2);

		// Проверяем, что заказ создался
		var order = await _context.Orders.FindAsync(result.OrderId);
		order.Should().NotBeNull();
		order!.OrderNumber.Should().Be("TEST-001");
		order.WindowCount.Should().Be(5);

		// Проверяем, что ProductionOrder создался
		var productionOrder = await _context.ProductionOrders.FindAsync(result.ProductionOrderId);
		productionOrder.Should().NotBeNull();
		productionOrder!.Lumber.Should().Be("Pine");
		productionOrder.Machine.Should().Be("Conturex");
		productionOrder.CurrentWorkplaceId.Should().Be(noneId);

		// Проверяем, что SupplyItems создались
		var supplyItems = await _context.SupplyItems
			.Where(si => si.OrderSupplyId == result.OrderSupplyId)
			.ToListAsync();
		supplyItems.Should().HaveCount(2);
	}

	[Fact]
	public async Task GetOrdersAsync_ShouldReturnPaginatedOrders()
	{
		// Arrange
		var workplaceId = Guid.NewGuid();
		var order1 = new Order
		{
			Id = Guid.NewGuid(),
			OrderNumber = "001",
			ReadyDate = DateTime.UtcNow.AddDays(1),
			WindowCount = 5
		};
		var order2 = new Order
		{
			Id = Guid.NewGuid(),
			OrderNumber = "002",
			ReadyDate = DateTime.UtcNow.AddDays(2),
			WindowCount = 10
		};

		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Test", IsWorkplace = true });
		_context.Orders.AddRange(order1, order2);
		_context.ProductionOrders.AddRange(
			new ProductionOrder { OrderId = order1.Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { OrderId = order2.Id, CurrentWorkplaceId = workplaceId }
		);
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrdersAsync(1, 10, "ready_date", "asc", null, null, null, null);

		// Assert
		result.Should().NotBeNull();
		result.Data.Should().HaveCount(2);
		result.Pagination.Total.Should().Be(2);
		result.Pagination.Page.Should().Be(1);
	}

	[Fact]
	public async Task GetOrdersAsync_WithOrderNumberFilter_ShouldReturnFilteredOrders()
	{
		// Arrange
		var workplaceId = Guid.NewGuid();
		var order1 = new Order { Id = Guid.NewGuid(), OrderNumber = "001", ReadyDate = DateTime.UtcNow };
		var order2 = new Order { Id = Guid.NewGuid(), OrderNumber = "002", ReadyDate = DateTime.UtcNow };

		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Test", IsWorkplace = true });
		_context.Orders.AddRange(order1, order2);
		_context.ProductionOrders.AddRange(
			new ProductionOrder { OrderId = order1.Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { OrderId = order2.Id, CurrentWorkplaceId = workplaceId }
		);
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrdersAsync(1, 10, "ready_date", "asc", null, "001", null, null);

		// Assert
		result.Data.Should().HaveCount(1);
		result.Data[0].OrderNumber.Should().Be("001");
	}

	[Fact]
	public async Task GetOrderByIdAsync_ShouldReturnOrderDetails()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var workplaceId = Guid.NewGuid();
		var order = new Order
		{
			Id = orderId,
			OrderNumber = "TEST-001",
			ReadyDate = DateTime.UtcNow,
			WindowCount = 5
		};
		var productionOrder = new ProductionOrder
		{
			OrderId = orderId,
			CurrentWorkplaceId = workplaceId
		};

		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Test", IsWorkplace = true });
		_context.Orders.Add(order);
		_context.ProductionOrders.Add(productionOrder);
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrderByIdAsync(orderId);

		// Assert
		result.Should().NotBeNull();
		result!.Id.Should().Be(orderId);
		result.OrderNumber.Should().Be("TEST-001");
		result.CurrentStatus.Should().Be("Test");
	}

	[Fact]
	public async Task DeleteOrderAsync_ShouldRemoveOrderAndRelatedData()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var productionOrderId = Guid.NewGuid();
		var orderSupplyId = Guid.NewGuid();

		var order = new Order { Id = orderId, OrderNumber = "DELETE-001" };
		var productionOrder = new ProductionOrder { Id = productionOrderId, OrderId = orderId };
		var orderSupply = new OrderSupply { Id = orderSupplyId, OrderId = orderId };

		_context.Orders.Add(order);
		_context.ProductionOrders.Add(productionOrder);
		_context.OrderSupplies.Add(orderSupply);
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.DeleteOrderAsync(orderId);

		// Assert
		result.Should().BeTrue();

		var deletedOrder = await _context.Orders.FindAsync(orderId);
		deletedOrder.Should().BeNull();

		var deletedProductionOrder = await _context.ProductionOrders.FindAsync(productionOrderId);
		deletedProductionOrder.Should().BeNull();

		var deletedOrderSupply = await _context.OrderSupplies.FindAsync(orderSupplyId);
		deletedOrderSupply.Should().BeNull();
	}

	[Fact]
	public async Task DeleteOrderAsync_WithNonExistentOrder_ShouldReturnFalse()
	{
		// Act
		var result = await _service.DeleteOrderAsync(Guid.NewGuid());

		// Assert
		result.Should().BeFalse();
	}

	// ====== GetOrderOperationLogsAsync ======

	[Fact]
	public async Task GetOrderOperationLogsAsync_ShouldReturnLogsSortedDescWithJoins()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var productionOrderId = Guid.NewGuid();
		var workplace1Id = Guid.NewGuid();
		var workplace2Id = Guid.NewGuid();
		var userId = Guid.NewGuid();
		var log1Id = Guid.NewGuid();
		var log2Id = Guid.NewGuid();
		var log3Id = Guid.NewGuid();

		var t1 = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
		var t2 = new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc);
		var t3 = new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Utc);

		_context.Workplaces.AddRange(
			new Workplace { Id = workplace1Id, Name = "Торцовка", Code = "CUTTING", IsWorkplace = true },
			new Workplace { Id = workplace2Id, Name = "Упаковка", Code = "PACKING", IsWorkplace = true });
		_context.Users.Add(new User { Id = userId, Email = "master@test.com", Name = "Мастер" });
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "OP-001" });
		_context.ProductionOrders.Add(new ProductionOrder { Id = productionOrderId, OrderId = orderId });
		_context.OperationLogs.AddRange(
			new OperationLog
			{
				Id = log1Id,
				ProductionOrderId = productionOrderId,
				WorkplaceId = workplace1Id,
				UserId = userId,
				OperationType = "START",
				OperationTime = t1,
				Notes = "Начало",
				Source = "API",
				CreatedAt = t1
			},
			new OperationLog
			{
				Id = log2Id,
				ProductionOrderId = productionOrderId,
				WorkplaceId = workplace1Id,
				UserId = userId,
				OperationType = "COMPLETE",
				OperationTime = t2,
				Notes = "Завершено",
				Source = "API",
				CreatedAt = t2
			},
			new OperationLog
			{
				Id = log3Id,
				ProductionOrderId = productionOrderId,
				WorkplaceId = workplace2Id,
				UserId = null,
				OperationType = "COMPLETE",
				OperationTime = t3,
				Notes = "Авто",
				Source = "auto",
				CreatedAt = t3
			});
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrderOperationLogsAsync("OP-001");

		// Assert
		result.Should().NotBeNull();
		result!.Should().HaveCount(3);

		// Сортировка: свежие сверху
		result[0].Id.Should().Be(log3Id);
		result[1].Id.Should().Be(log2Id);
		result[2].Id.Should().Be(log1Id);

		// JOIN с Workplace
		result[0].WorkplaceName.Should().Be("Упаковка");
		result[0].WorkplaceCode.Should().Be("PACKING");
		result[1].WorkplaceName.Should().Be("Торцовка");
		result[1].WorkplaceCode.Should().Be("CUTTING");

		// JOIN с Users: null для системного, имя для пользовательского
		result[0].UserId.Should().BeNull();
		result[0].UserName.Should().BeNull();
		result[2].UserId.Should().Be(userId);
		result[2].UserName.Should().Be("Мастер");

		// Остальные поля
		result[2].OperationType.Should().Be("START");
		result[2].Notes.Should().Be("Начало");
		result[2].Source.Should().Be("API");
	}

	[Fact]
	public async Task GetOrderOperationLogsAsync_ByIdentifier_ShouldResolveBothGuidAndOrderNumber()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var productionOrderId = Guid.NewGuid();
		var workplaceId = Guid.NewGuid();
		var t = DateTime.UtcNow;

		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Сборка", Code = "ASSEMBLY", IsWorkplace = true });
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "OP-123" });
		_context.ProductionOrders.Add(new ProductionOrder { Id = productionOrderId, OrderId = orderId });
		_context.OperationLogs.Add(new OperationLog
		{
			Id = Guid.NewGuid(),
			ProductionOrderId = productionOrderId,
			WorkplaceId = workplaceId,
			OperationType = "START",
			OperationTime = t,
			CreatedAt = t
		});
		await _context.SaveChangesAsync();

		// Act
		var byGuid = await _service.GetOrderOperationLogsAsync(orderId.ToString());
		var byNumber = await _service.GetOrderOperationLogsAsync("OP-123");

		// Assert
		byGuid.Should().NotBeNull();
		byGuid!.Should().HaveCount(1);
		byGuid[0].WorkplaceName.Should().Be("Сборка");

		byNumber.Should().NotBeNull();
		byNumber!.Should().HaveCount(1);
		byNumber[0].Id.Should().Be(byGuid[0].Id);
	}

	[Fact]
	public async Task GetOrderOperationLogsAsync_WithoutProductionOrder_ShouldReturnEmptyList()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "NO-PROD" });
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrderOperationLogsAsync("NO-PROD");

		// Assert
		result.Should().NotBeNull();     // не null — заказ есть
		result!.Should().BeEmpty();       // но логов нет
	}

	[Fact]
	public async Task GetOrderOperationLogsAsync_WhenOrderNotFound_ShouldReturnNull()
	{
		// Act
		var result = await _service.GetOrderOperationLogsAsync("NON-EXISTENT");
		var resultByGuid = await _service.GetOrderOperationLogsAsync(Guid.NewGuid().ToString());

		// Assert
		result.Should().BeNull();
		resultByGuid.Should().BeNull();
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WhenCommercialExists_ShouldUpdateNotCreateDuplicate()
	{
		// Arrange: заказ + уже существующая пустая OrderCommercial (как после CreateOrderAsync)
		var orderId = Guid.NewGuid();
		var existingCommercialId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "UPD-COMM-001" });
		_context.OrderCommercials.Add(new OrderCommercial
		{
			Id = existingCommercialId,
			OrderId = orderId,
			Currency = "RUB",
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			Amount = 150000m,
			Currency = "RUB",
			CustomerName = "ООО Тест"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert
		result.Should().NotBeNull();
		result.Amount.Should().Be(150000m);
		result.CustomerName.Should().Be("ООО Тест");
		result.Currency.Should().Be("RUB");

		// В БД — ровно одна запись (та же самая), без дубликата
		var allCommercials = await _context.OrderCommercials
			.Where(oc => oc.OrderId == orderId)
			.ToListAsync();
		allCommercials.Should().HaveCount(1);
		allCommercials[0].Id.Should().Be(existingCommercialId);
		allCommercials[0].Amount.Should().Be(150000m);
		allCommercials[0].CustomerName.Should().Be("ООО Тест");
	}

	// ====== UpdateOrderCommercialAsync: резолвинг Customer ======

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithNewCustomerName_ShouldCreateCustomerAndLinkIt()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "CUST-NEW" });
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			CustomerName = "ООО Новая Компания",
			Amount = 100000m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert: Customer создан
		var customers = await _context.Customers.ToListAsync();
		customers.Should().HaveCount(1);
		var customer = customers[0];
		customer.Name.Should().Be("ООО Новая Компания");
		customer.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
		customer.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

		// OrderCommercial связан с Customer
		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.CustomerId.Should().Be(customer.Id);
		commercial.CustomerName.Should().Be("ООО Новая Компания");

		// Ответ DTO тоже содержит связь
		result.CustomerId.Should().Be(customer.Id);
		result.CustomerName.Should().Be("ООО Новая Компания");
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithExistingCustomerName_ShouldReuseCustomerCaseInsensitive()
	{
		// Arrange: в БД уже есть "ООО Ромашка" (с правильным регистром)
		var orderId = Guid.NewGuid();
		var existingCustomerId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "CUST-EXIST" });
		_context.Customers.Add(new Customer
		{
			Id = existingCustomerId,
			Name = "ООО Ромашка",
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		// Пользователь вводит то же имя в нижнем регистре
		var dto = new OrderCommercialRequestDto
		{
			CustomerName = "ооо ромашка",
			Amount = 50000m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert: новый Customer НЕ создан
		var customers = await _context.Customers.ToListAsync();
		customers.Should().HaveCount(1);

		// OrderCommercial связан с существующим, а CustomerName нормализован
		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.CustomerId.Should().Be(existingCustomerId);
		commercial.CustomerName.Should().Be("ООО Ромашка");  // ← нормализовано

		result.CustomerId.Should().Be(existingCustomerId);
		result.CustomerName.Should().Be("ООО Ромашка");
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithCustomerId_ShouldNotCreateNewCustomer()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var customerId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "CUST-BY-ID" });
		_context.Customers.Add(new Customer
		{
			Id = customerId,
			Name = "ООО Существующий",
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			CustomerId = customerId,
			// CustomerName не передаём — должен взяться из Customer.Name
			Amount = 75000m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert: новых Customer не создано
		var customerCount = await _context.Customers.CountAsync();
		customerCount.Should().Be(1);

		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.CustomerId.Should().Be(customerId);
		commercial.CustomerName.Should().Be("ООО Существующий");  // ← из Customer.Name

		result.CustomerId.Should().Be(customerId);
		result.CustomerName.Should().Be("ООО Существующий");
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithNonExistentCustomerId_ShouldThrow()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "CUST-BAD-ID" });
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			CustomerId = Guid.NewGuid(),  // не существует
			Amount = 10000m
		};

		// Act + Assert
		var act = async () => await _service.UpdateOrderCommercialAsync(orderId, dto);
		await act.Should().ThrowAsync<Exception>()
			.WithMessage($"Контрагент {dto.CustomerId} не найден");

		// В БД ничего не создалось
		(await _context.Customers.CountAsync()).Should().Be(0);
		(await _context.OrderCommercials.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithNullCustomerData_ShouldKeepBothNull()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "CUST-NULL" });
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			CustomerId = null,
			CustomerName = null,
			Amount = 999m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert: Customer не создан, OrderCommercial.CustomerId/Name = null
		(await _context.Customers.CountAsync()).Should().Be(0);

		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.CustomerId.Should().BeNull();
		commercial.CustomerName.Should().BeNull();

		result.CustomerId.Should().BeNull();
		result.CustomerName.Should().BeNull();
		result.Amount.Should().Be(999m);
	}

	// ====== UpdateOrderCommercialAsync: резолвинг Manager ======

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithManagerId_ShouldSetManager()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var managerId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "MGR-BY-ID" });
		_context.Users.Add(new User
		{
			Id = managerId,
			Email = "manager@test.com",
			Name = "Иван Менеджеров",
			IsActive = true
		});
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			ManagerId = managerId,
			Amount = 50000m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert
		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.ManagerId.Should().Be(managerId);

		result.ManagerId.Should().Be(managerId);
		result.ManagerName.Should().Be("Иван Менеджеров");
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithManagerName_ShouldResolveManagerByName()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var managerId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "MGR-BY-NAME" });
		_context.Users.Add(new User
		{
			Id = managerId,
			Email = "petr@test.com",
			Name = "Пётр Продавцов",
			IsActive = true
		});
		await _context.SaveChangesAsync();

		// Вводим имя в нижнем регистре — должно найтись case-insensitive
		var dto = new OrderCommercialRequestDto
		{
			ManagerName = "пётр продавцов",
			Amount = 80000m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert
		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.ManagerId.Should().Be(managerId);

		result.ManagerId.Should().Be(managerId);
		result.ManagerName.Should().Be("Пётр Продавцов");  // нормализовано из User.Name
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithNonExistentManagerId_ShouldThrow()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "MGR-BAD-ID" });
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			ManagerId = Guid.NewGuid(),
			Amount = 10000m
		};

		// Act + Assert
		var act = async () => await _service.UpdateOrderCommercialAsync(orderId, dto);
		await act.Should().ThrowAsync<Exception>()
			.WithMessage($"Менеджер {dto.ManagerId} не найден");

		(await _context.OrderCommercials.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithNonExistentManagerName_ShouldThrow()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "MGR-BAD-NAME" });
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			ManagerName = "Несуществующий Менеджер",
			Amount = 10000m
		};

		// Act + Assert
		var act = async () => await _service.UpdateOrderCommercialAsync(orderId, dto);
		await act.Should().ThrowAsync<Exception>()
			.WithMessage("Менеджер 'Несуществующий Менеджер' не найден");

		(await _context.OrderCommercials.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task UpdateOrderCommercialAsync_WithNullManager_ShouldKeepNull()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "MGR-NULL" });
		await _context.SaveChangesAsync();

		var dto = new OrderCommercialRequestDto
		{
			ManagerId = null,
			ManagerName = null,
			Amount = 12345m,
			Currency = "RUB"
		};

		// Act
		var result = await _service.UpdateOrderCommercialAsync(orderId, dto);

		// Assert
		var commercial = await _context.OrderCommercials.FirstAsync(oc => oc.OrderId == orderId);
		commercial.ManagerId.Should().BeNull();

		result.ManagerId.Should().BeNull();
		result.ManagerName.Should().BeNull();
	}

	// ====== BeginOrderWorkplaceAsync: публикация OrderStarted ======

	[Fact]
	public async Task BeginOrderWorkplaceAsync_WhenNoFootprints_ShouldPublishOrderStarted()
	{
		// Arrange
		var noneId = Guid.NewGuid();
		var startWorkplaceId = Guid.NewGuid();
		var nextWorkplaceId = Guid.NewGuid();
		var orderId = Guid.NewGuid();
		var productionOrderId = Guid.NewGuid();
		var userId = Guid.NewGuid();
		var eventId = Guid.NewGuid();
		var roleId = Guid.NewGuid();

		_context.Workplaces.AddRange(
			new Workplace { Id = noneId, Name = "none", Code = "NONE", IsWorkplace = false },
			new Workplace { Id = startWorkplaceId, Name = "Торцовка", Code = "CUTTING", IsWorkplace = true },
			new Workplace { Id = nextWorkplaceId, Name = "Профилирование", Code = "PROFILING", IsWorkplace = true });

		_context.WorkplaceTransitions.AddRange(
			new WorkplaceTransition { Id = Guid.NewGuid(), FromWorkplaceId = noneId, ToWorkplaceId = startWorkplaceId, CreatedAt = DateTime.UtcNow },
			new WorkplaceTransition { Id = Guid.NewGuid(), FromWorkplaceId = startWorkplaceId, ToWorkplaceId = nextWorkplaceId, CreatedAt = DateTime.UtcNow });

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "START-NOTIF-001" });
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = productionOrderId,
			OrderId = orderId,
			CurrentWorkplaceId = noneId
		});

		// Событие ORDER_STARTED + активная подписка на роль
		_context.NotificationEvents.Add(new NotificationEvent
		{
			Id = eventId,
			EventCode = "ORDER_STARTED",
			Description = "Заказ взят в работу"
		});
		_context.NotificationSubscriptions.Add(new NotificationSubscription
		{
			Id = Guid.NewGuid(),
			EventId = eventId,
			RoleId = roleId,
			Severity = "Info",
			IsActive = true,
			CreatedAt = DateTime.UtcNow
		});

		await _context.SaveChangesAsync();

		// Sanity check: до вызова уведомлений нет
		(await _context.OrderNotifications.CountAsync()).Should().Be(0);

		// Act
		var result = await _service.BeginOrderWorkplaceAsync(
			productionOrderId, startWorkplaceId, userId, "Старт", "Test");

		// Assert: операция успешна
		result.Success.Should().BeTrue();

		// Assert: уведомление OrderStarted создано
		var notifications = await _context.OrderNotifications.ToListAsync();
		notifications.Should().HaveCount(1);

		var notification = notifications[0];
		notification.OrderId.Should().Be(orderId);
		notification.EventId.Should().Be(eventId);
		notification.RoleId.Should().Be(roleId);
		notification.UserId.Should().BeNull();
		notification.Severity.Should().Be("Info");
	}

	// ====== Favorites ======

	[Fact]
	public async Task AddFavoriteAsync_ShouldCreateFavorite()
	{
		// Arrange
		var userId = Guid.NewGuid();
		var orderId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "FAV-001" });
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.AddFavoriteAsync(userId, orderId);

		// Assert
		result.Should().BeTrue();

		var favorites = await _context.OrderFavorites.ToListAsync();
		favorites.Should().HaveCount(1);
		favorites[0].UserId.Should().Be(userId);
		favorites[0].OrderId.Should().Be(orderId);
		favorites[0].CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
	}

	[Fact]
	public async Task AddFavoriteAsync_WhenAlreadyExists_ShouldBeIdempotent()
	{
		// Arrange
		var userId = Guid.NewGuid();
		var orderId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "FAV-002" });
		_context.OrderFavorites.Add(new OrderFavorite
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			OrderId = orderId,
			CreatedAt = DateTime.UtcNow.AddHours(-1)
		});
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.AddFavoriteAsync(userId, orderId);

		// Assert
		result.Should().BeTrue();
		(await _context.OrderFavorites.CountAsync()).Should().Be(1);
	}

	[Fact]
	public async Task AddFavoriteAsync_WhenOrderNotFound_ShouldReturnFalse()
	{
		// Act
		var result = await _service.AddFavoriteAsync(Guid.NewGuid(), Guid.NewGuid());

		// Assert
		result.Should().BeFalse();
		(await _context.OrderFavorites.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task RemoveFavoriteAsync_ShouldDeleteFavorite()
	{
		// Arrange
		var userId = Guid.NewGuid();
		var orderId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "FAV-003" });
		_context.OrderFavorites.Add(new OrderFavorite
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			OrderId = orderId,
			CreatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.RemoveFavoriteAsync(userId, orderId);

		// Assert
		result.Should().BeTrue();
		(await _context.OrderFavorites.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task RemoveFavoriteAsync_WhenNotExists_ShouldBeIdempotent()
	{
		// Act
		var result = await _service.RemoveFavoriteAsync(Guid.NewGuid(), Guid.NewGuid());

		// Assert
		result.Should().BeTrue();
		(await _context.OrderFavorites.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task GetFavoriteOrdersAsync_ShouldReturnOnlyUserFavoritesOrderedByCreatedAtDesc()
	{
		// Arrange
		var userId = Guid.NewGuid();
		var otherUserId = Guid.NewGuid();
		var workplaceId = Guid.NewGuid();

		var order1Id = Guid.NewGuid();
		var order2Id = Guid.NewGuid();
		var order3Id = Guid.NewGuid();  // не в избранном

		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Сборка", IsWorkplace = true });

		_context.Orders.AddRange(
			new Order { Id = order1Id, OrderNumber = "FAV-101" },
			new Order { Id = order2Id, OrderNumber = "FAV-102" },
			new Order { Id = order3Id, OrderNumber = "FAV-103" });

		_context.ProductionOrders.AddRange(
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order1Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order2Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order3Id, CurrentWorkplaceId = workplaceId });

		_context.OrderFavorites.AddRange(
			new OrderFavorite
			{
				Id = Guid.NewGuid(),
				UserId = userId,
				OrderId = order1Id,
				CreatedAt = DateTime.UtcNow.AddHours(-2)  // старее
			},
			new OrderFavorite
			{
				Id = Guid.NewGuid(),
				UserId = userId,
				OrderId = order2Id,
				CreatedAt = DateTime.UtcNow.AddHours(-1)  // свежее
			},
			new OrderFavorite
			{
				Id = Guid.NewGuid(),
				UserId = otherUserId,                     // чужое избранное
				OrderId = order3Id,
				CreatedAt = DateTime.UtcNow
			});

		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetFavoriteOrdersAsync(userId);

		// Assert
		result.Should().HaveCount(2);
		result.Should().OnlyContain(o => o.Id == order1Id || o.Id == order2Id);
		result.Should().NotContain(o => o.Id == order3Id);

		// Свежие закладки сверху (order2 раньше order1)
		result[0].Id.Should().Be(order2Id);
		result[1].Id.Should().Be(order1Id);

		// Все помечены IsFavorite
		result.Should().OnlyContain(o => o.IsFavorite);
	}

	[Fact]
	public async Task GetFavoriteOrdersAsync_WhenNoFavorites_ShouldReturnEmptyList()
	{
		// Act
		var result = await _service.GetFavoriteOrdersAsync(Guid.NewGuid());

		// Assert
		result.Should().NotBeNull();
		result.Should().BeEmpty();
	}

	// ====== Buck (обсада) ======

	[Fact]
	public async Task CreateOrderAsync_ShouldPersistBuckFields()
	{
		// Arrange
		var noneId = Guid.NewGuid();
		_context.Workplaces.Add(new Workplace { Id = noneId, Name = "none", Code = "NONE", IsWorkplace = false });
		_context.SupplyTypes.Add(new SupplyType { Id = Guid.NewGuid(), Name = "lumber", IsActive = true });
		await _context.SaveChangesAsync();

		var request = new OrderRequestDto
		{
			OrderNumber = "BUCK-001",
			WindowCount = 2,
			WindowArea = 4.5m,
			PlateCount = 1,
			PlateArea = 2.0m,
			BuckCount = 5,
			BuckArea = 3.75m
		};

		// Act
		var result = await _service.CreateOrderAsync(request);

		// Assert
		var order = await _context.Orders.FindAsync(result.OrderId);
		order.Should().NotBeNull();
		order!.BuckCount.Should().Be(5);
		order.BuckArea.Should().Be(3.75m);
	}

	[Fact]
	public async Task UpdateOrderAsync_ShouldUpdateBuckFields()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		var productionOrderId = Guid.NewGuid();

		_context.Orders.Add(new Order
		{
			Id = orderId,
			OrderNumber = "BUCK-UPD-001",
			BuckCount = 0,
			BuckArea = 0m
		});
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = productionOrderId,
			OrderId = orderId
		});
		await _context.SaveChangesAsync();

		var dto = new OrderRequestDto
		{
			OrderNumber = "BUCK-UPD-001",
			BuckCount = 7,
			BuckArea = 5.25m
		};

		// Act
		var result = await _service.UpdateOrderAsync(orderId, dto);

		// Assert
		result.Should().BeTrue();
		var updated = await _context.Orders.FindAsync(orderId);
		updated!.BuckCount.Should().Be(7);
		updated.BuckArea.Should().Be(5.25m);
	}

	[Fact]
	public async Task GetOrderForEditAsync_ShouldReturnBuckFields()
	{
		// Arrange
		var orderId = Guid.NewGuid();
		_context.Orders.Add(new Order
		{
			Id = orderId,
			OrderNumber = "BUCK-EDIT-001",
			BuckCount = 3,
			BuckArea = 1.5m
		});
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = Guid.NewGuid(),
			OrderId = orderId
		});
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrderForEditAsync(orderId);

		// Assert
		result.Should().NotBeNull();
		result!.BuckCount.Should().Be(3);
		result.BuckArea.Should().Be(1.5m);
	}

	[Fact]
	public async Task GetOrdersAsync_ShouldIncludeBuckFieldsInOrderDto()
	{
		// Arrange
		var workplaceId = Guid.NewGuid();
		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Сборка", IsWorkplace = true });
		_context.Orders.Add(new Order
		{
			Id = Guid.NewGuid(),
			OrderNumber = "BUCK-LIST-001",
			BuckCount = 4,
			BuckArea = 2.5m,
			ReadyDate = DateTime.UtcNow.AddDays(1)
		});
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = Guid.NewGuid(),
			OrderId = _context.Orders.Local.First().Id,
			CurrentWorkplaceId = workplaceId
		});
		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrdersAsync(1, 10, "ReadyDate", "asc", null, null, null, null);

		// Assert
		result.Data.Should().HaveCount(1);
		result.Data[0].BuckCount.Should().Be(4);
		result.Data[0].BuckArea.Should().Be(2.5m);
	}

	[Fact]
	public async Task GetOrdersAsync_ShouldSumBuckInTotals()
	{
		// Arrange
		var workplaceId = Guid.NewGuid();
		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Сборка", IsWorkplace = true });

		var order1Id = Guid.NewGuid();
		var order2Id = Guid.NewGuid();

		_context.Orders.AddRange(
			new Order { Id = order1Id, OrderNumber = "BUCK-TOT-001", BuckCount = 3, BuckArea = 1.5m, ReadyDate = DateTime.UtcNow },
			new Order { Id = order2Id, OrderNumber = "BUCK-TOT-002", BuckCount = 2, BuckArea = 2.5m, ReadyDate = DateTime.UtcNow });

		_context.ProductionOrders.AddRange(
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order1Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order2Id, CurrentWorkplaceId = workplaceId });

		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetOrdersAsync(1, 10, "ReadyDate", "asc", null, null, null, null);

		// Assert
		var totals = result.Totals as OrderTotalsDto;
		totals.Should().NotBeNull();
		totals!.BuckCountTotal.Should().Be(5);       // 3 + 2
		totals.BuckAreaTotal.Should().Be(4.0m);      // 1.5 + 2.5
	}

	[Fact]
	public async Task GetFavoriteSalesOrdersAsync_ShouldReturnOnlyUserFavoritesOrderedByCreatedAtDesc()
	{
		// Arrange
		var userId = Guid.NewGuid();
		var otherUserId = Guid.NewGuid();
		var workplaceId = Guid.NewGuid();
		var managerId = Guid.NewGuid();

		var order1Id = Guid.NewGuid();
		var order2Id = Guid.NewGuid();
		var order3Id = Guid.NewGuid();  // не в избранном

		_context.Workplaces.Add(new Workplace { Id = workplaceId, Name = "Сборка", IsWorkplace = true });
		_context.Users.Add(new User
		{
			Id = managerId,
			Email = "manager@test.com",
			Name = "Менеджер",
			IsActive = true
		});

		_context.Orders.AddRange(
			new Order { Id = order1Id, OrderNumber = "SFAV-101" },
			new Order { Id = order2Id, OrderNumber = "SFAV-102" },
			new Order { Id = order3Id, OrderNumber = "SFAV-103" });

		_context.ProductionOrders.AddRange(
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order1Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order2Id, CurrentWorkplaceId = workplaceId },
			new ProductionOrder { Id = Guid.NewGuid(), OrderId = order3Id, CurrentWorkplaceId = workplaceId });

		_context.OrderCommercials.AddRange(
			new OrderCommercial
			{
				Id = Guid.NewGuid(),
				OrderId = order1Id,
				ManagerId = managerId,
				Amount = 100000m,
				Currency = "RUB",
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = DateTime.UtcNow
			},
			new OrderCommercial
			{
				Id = Guid.NewGuid(),
				OrderId = order2Id,
				ManagerId = managerId,
				Amount = 200000m,
				Currency = "RUB",
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = DateTime.UtcNow
			});

		_context.OrderFavorites.AddRange(
			new OrderFavorite
			{
				Id = Guid.NewGuid(),
				UserId = userId,
				OrderId = order1Id,
				CreatedAt = DateTime.UtcNow.AddHours(-2)   // старее
			},
			new OrderFavorite
			{
				Id = Guid.NewGuid(),
				UserId = userId,
				OrderId = order2Id,
				CreatedAt = DateTime.UtcNow.AddHours(-1)   // свежее
			},
			new OrderFavorite
			{
				Id = Guid.NewGuid(),
				UserId = otherUserId,                     // чужое избранное
				OrderId = order3Id,
				CreatedAt = DateTime.UtcNow
			});

		await _context.SaveChangesAsync();

		// Act
		var result = await _service.GetFavoriteSalesOrdersAsync(userId);

		// Assert
		result.Should().HaveCount(2);
		result.Should().Contain(o => o.Id == order1Id);
		result.Should().Contain(o => o.Id == order2Id);
		result.Should().NotContain(o => o.Id == order3Id);

		// Свежие закладки сверху
		result[0].Id.Should().Be(order2Id);
		result[1].Id.Should().Be(order1Id);

		// IsFavorite = true
		result.Should().OnlyContain(o => o.IsFavorite);

		// Поля из OrderCommercial (JOIN с Manager)
		result[0].ManagerId.Should().Be(managerId);
		result[0].ManagerName.Should().Be("Менеджер");
		result[0].Amount.Should().Be(200000m);
	}

	[Fact]
	public async Task GetFavoriteSalesOrdersAsync_WhenNoFavorites_ShouldReturnEmptyList()
	{
		// Act
		var result = await _service.GetFavoriteSalesOrdersAsync(Guid.NewGuid());

		// Assert
		result.Should().NotBeNull();
		result.Should().BeEmpty();
	}

	// ====== Lumber Calculations (задания на брус) ======

	[Fact]
	public async Task CreateLumberCalculationAsync_ShouldCreateCalculationWithItemsAndOrderLinks()
	{
		// Arrange
		var order1Id = Guid.NewGuid();
		var order2Id = Guid.NewGuid();

		_context.Orders.AddRange(
			new Order { Id = order1Id, OrderNumber = "KLAES-101" },
			new Order { Id = order2Id, OrderNumber = "KLAES-102" });
		await _context.SaveChangesAsync();

		var userId = Guid.NewGuid();
		var request = new CreateLumberCalculationRequestDto
		{
			ProductionPeriodStart = new DateTime(2026, 1, 1),
			ProductionPeriodEnd = new DateTime(2026, 1, 31),
			Items =
			[
				new CreateLumberCalculationItemDto
			{
				SectionType = "Lumber",
				Name = "78x82 со штапиком",
				Thickness = 78,
				Width = 82,
				HasGlazingBead = true,
				WoodType = "Сращённая",
				IsSolidLamella = false,
				TotalQuantity = 100m,
				Unit = "м",
				OrderNumbers = ["KLAES-101", "KLAES-102"]
			},
			new CreateLumberCalculationItemDto
			{
				SectionType = "GlazingBead",
				Name = "Штапик 20x30",
				Thickness = 20,
				Width = 30,
				HasGlazingBead = false,
				WoodType = "Сращённая",
				IsSolidLamella = false,
				TotalQuantity = 50m,
				Unit = "м",
				OrderNumbers = ["KLAES-101"]
			}
			]
		};

		// Act
		var result = await _service.CreateLumberCalculationAsync(request, userId);

		// Assert
		result.Should().NotBeNull();
		result.Id.Should().NotBeEmpty();
		result.CreatedBy.Should().Be(userId);
		result.ProductionPeriodStart.Should().Be(new DateTime(2026, 1, 1));
		result.ProductionPeriodEnd.Should().Be(new DateTime(2026, 1, 31));
		result.Items.Should().HaveCount(2);

		// Позиция 1 — связана с двумя заказами
		var item1 = result.Items.First(i => i.SectionType == "Lumber");
		item1.TotalQuantity.Should().Be(100m);
		item1.OrderIds.Should().HaveCount(2);
		item1.OrderNumbers.Should().BeEquivalentTo(["KLAES-101", "KLAES-102"]);

		// Позиция 2 — связана с одним заказом
		var item2 = result.Items.First(i => i.SectionType == "GlazingBead");
		item2.TotalQuantity.Should().Be(50m);
		item2.OrderIds.Should().ContainSingle();
		item2.OrderNumbers.Should().BeEquivalentTo(["KLAES-101"]);

		// В БД — 1 документ, 2 позиции, 3 связи
		(await _context.LumberCalculations.CountAsync()).Should().Be(1);
		(await _context.LumberCalculationItems.CountAsync()).Should().Be(2);
		(await _context.LumberCalculationItemOrders.CountAsync()).Should().Be(3);
	}

	[Fact]
	public async Task CreateLumberCalculationAsync_WhenOrderNumberNotFound_ShouldSkipLinkButSaveItem()
	{
		// Arrange
		var order1Id = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = order1Id, OrderNumber = "EXISTING-001" });
		await _context.SaveChangesAsync();

		var request = new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
			{
				SectionType = "Lumber",
				Thickness = 78,
				Width = 82,
				TotalQuantity = 10m,
				OrderNumbers = ["EXISTING-001", "NON-EXISTENT-999"]
			}
			]
		};

		// Act
		var result = await _service.CreateLumberCalculationAsync(request, null);

		// Assert
		result.Items.Should().HaveCount(1);
		result.Items[0].OrderIds.Should().HaveCount(1);          // только существующий
		result.Items[0].OrderNumbers.Should().BeEquivalentTo(["EXISTING-001"]);

		(await _context.LumberCalculationItems.CountAsync()).Should().Be(1);
		(await _context.LumberCalculationItemOrders.CountAsync()).Should().Be(1);
	}

	[Fact]
	public async Task CreateLumberCalculationAsync_WithEmptyItems_ShouldThrow()
	{
		// Arrange
		var request = new CreateLumberCalculationRequestDto { Items = [] };

		// Act + Assert
		var act = async () => await _service.CreateLumberCalculationAsync(request, null);
		await act.Should().ThrowAsync<ArgumentException>();
	}

	[Fact]
	public async Task GetLumberCalculationAsync_ShouldReturnCalculationWithDetails()
	{
		// Arrange
		var order1Id = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = order1Id, OrderNumber = "DETAIL-001" });
		await _context.SaveChangesAsync();

		var userId = Guid.NewGuid();
		var userName = "Иван Петров";
		_context.Users.Add(new User
		{
			Id = userId,
			Email = "ivan@test.com",
			Name = userName,
			IsActive = true
		});
		await _context.SaveChangesAsync();

		var created = await _service.CreateLumberCalculationAsync(new CreateLumberCalculationRequestDto
		{
			ProductionPeriodStart = new DateTime(2026, 2, 1),
			Items =
			[
				new CreateLumberCalculationItemDto
			{
				SectionType = "Lumber",
				Name = "78x82",
				Thickness = 78,
				Width = 82,
				TotalQuantity = 25m,
				OrderNumbers = ["DETAIL-001"]
			}
			]
		}, userId);

		// Act
		var result = await _service.GetLumberCalculationAsync(created.Id);

		// Assert
		result.Should().NotBeNull();
		result!.Id.Should().Be(created.Id);
		result.CreatedBy.Should().Be(userId);
		result.CreatedByName.Should().Be(userName);
		result.Items.Should().HaveCount(1);
		result.Items[0].OrderNumbers.Should().BeEquivalentTo(["DETAIL-001"]);
	}

	[Fact]
	public async Task GetLumberCalculationAsync_WhenNotFound_ShouldReturnNull()
	{
		// Act
		var result = await _service.GetLumberCalculationAsync(Guid.NewGuid());

		// Assert
		result.Should().BeNull();
	}

	[Fact]
	public async Task GetLumberCalculationsAsync_ShouldReturnPaginatedListWithAggregates()
	{
		// Arrange
		var order1Id = Guid.NewGuid();
		var order2Id = Guid.NewGuid();
		_context.Orders.AddRange(
			new Order { Id = order1Id, OrderNumber = "AGG-001" },
			new Order { Id = order2Id, OrderNumber = "AGG-002" });
		await _context.SaveChangesAsync();

		// Создаём два документа
		await _service.CreateLumberCalculationAsync(new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
			{
				SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 10m,
				OrderNumbers = ["AGG-001"]
			}
			]
		}, null);

		await _service.CreateLumberCalculationAsync(new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
			{
				SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 20m,
				OrderNumbers = ["AGG-002"]
			}
			]
		}, null);

		// Act
		var result = await _service.GetLumberCalculationsAsync(1, 10);

		// Assert
		result.Data.Should().HaveCount(2);
		result.Pagination.Total.Should().Be(2);

		// Сортировка по CreatedAt desc — оба документа созданы почти одновременно.
		// Проверяем агрегаты для каждого.
		result.Data.All(d => d.ItemsCount == 1).Should().BeTrue();
		result.Data.All(d => d.OrdersCount == 1).Should().BeTrue();
		result.Data.Sum(d => d.TotalQuantity).Should().Be(30m);
	}

	[Fact]
	public async Task DeleteLumberCalculationAsync_ShouldRemoveCalculationAndItems()
	{
		// Arrange
		var order1Id = Guid.NewGuid();
		_context.Orders.Add(new Order { Id = order1Id, OrderNumber = "DEL-001" });
		await _context.SaveChangesAsync();

		var created = await _service.CreateLumberCalculationAsync(new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
			{
				SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 10m,
				OrderNumbers = ["DEL-001"]
			}
			]
		}, null);

		// Act
		var result = await _service.DeleteLumberCalculationAsync(created.Id);

		// Assert
		result.Should().BeTrue();

		(await _context.LumberCalculations.CountAsync()).Should().Be(0);
		(await _context.LumberCalculationItems.CountAsync()).Should().Be(0);
		(await _context.LumberCalculationItemOrders.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task DeleteLumberCalculationAsync_WhenNotFound_ShouldReturnFalse()
	{
		// Act
		var result = await _service.DeleteLumberCalculationAsync(Guid.NewGuid());

		// Assert
		result.Should().BeFalse();
	}

	// ====== SandingStarted (уведомление при переходе SANDING → Active) ======

	[Fact]
	public async Task UpdateStatusAsync_WhenSandingGoesActive_ShouldPublishSandingStarted()
	{
		// Arrange
		var productionOrderId = Guid.NewGuid();
		var orderId = Guid.NewGuid();
		var sandingWorkplaceId = Guid.NewGuid();
		var sandingEventId = Guid.NewGuid();
		var roleId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "SAND-001" });
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = productionOrderId,
			OrderId = orderId
		});
		_context.Workplaces.Add(new Workplace
		{
			Id = sandingWorkplaceId,
			Name = "Шлифовка",
			Code = "SANDING",
			IsWorkplace = true
		});
		_context.NotificationEvents.Add(new NotificationEvent
		{
			Id = sandingEventId,
			EventCode = "SANDING_STARTED",
			Description = "Заказ взят в работу на шлифовке"
		});
		_context.NotificationSubscriptions.Add(new NotificationSubscription
		{
			Id = Guid.NewGuid(),
			EventId = sandingEventId,
			RoleId = roleId,
			Severity = "Info",
			IsActive = true,
			CreatedAt = DateTime.UtcNow
		});
		_context.OrderFootprints.Add(new OrderFootprint
		{
			Id = Guid.NewGuid(),
			ProductionOrderId = productionOrderId,
			WorkplaceId = sandingWorkplaceId,
			Status = "pending",
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		(await _context.OrderNotifications.CountAsync()).Should().Be(0);

		// Act — через публичный API (BeginOrderWorkplaceAsync создаёт путь + активирует)
		await _service.BeginOrderWorkplaceAsync(
			productionOrderId, sandingWorkplaceId, Guid.NewGuid(), "Старт шлифовки", "Test");

		// Assert
		var notifications = await _context.OrderNotifications.ToListAsync();
		notifications.Should().HaveCount(1);

		var n = notifications[0];
		n.OrderId.Should().Be(orderId);
		n.EventId.Should().Be(sandingEventId);
		n.RoleId.Should().Be(roleId);
		n.Severity.Should().Be("Info");
	}

	[Fact]
	public async Task UpdateStatusAsync_WhenNonSandingWorkplaceGoesActive_ShouldNotPublishSandingStarted()
	{
		// Arrange
		var productionOrderId = Guid.NewGuid();
		var orderId = Guid.NewGuid();
		var assemblyWorkplaceId = Guid.NewGuid();
		var sandingEventId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "SAND-NEG-001" });
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = productionOrderId,
			OrderId = orderId
		});
		_context.Workplaces.Add(new Workplace
		{
			Id = assemblyWorkplaceId,
			Name = "Сборка",
			Code = "ASSEMBLY",
			IsWorkplace = true
		});
		_context.NotificationEvents.Add(new NotificationEvent
		{
			Id = sandingEventId,
			EventCode = "SANDING_STARTED",
			Description = "Заказ взят в работу на шлифовке"
		});
		_context.NotificationSubscriptions.Add(new NotificationSubscription
		{
			Id = Guid.NewGuid(),
			EventId = sandingEventId,
			RoleId = Guid.NewGuid(),
			Severity = "Info",
			IsActive = true,
			CreatedAt = DateTime.UtcNow
		});
		_context.OrderFootprints.Add(new OrderFootprint
		{
			Id = Guid.NewGuid(),
			ProductionOrderId = productionOrderId,
			WorkplaceId = assemblyWorkplaceId,
			Status = "pending",
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		// Act
		await _service.BeginOrderWorkplaceAsync(
			productionOrderId, assemblyWorkplaceId, Guid.NewGuid(), "Старт сборки", "Test");

		// Assert
		(await _context.OrderNotifications.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task UpdateStatusAsync_WhenSandingCompletes_ShouldNotPublishSandingStarted()
	{
		// Arrange
		var productionOrderId = Guid.NewGuid();
		var orderId = Guid.NewGuid();
		var sandingWorkplaceId = Guid.NewGuid();
		var sandingEventId = Guid.NewGuid();

		_context.Orders.Add(new Order { Id = orderId, OrderNumber = "SAND-COMP-001" });
		_context.ProductionOrders.Add(new ProductionOrder
		{
			Id = productionOrderId,
			OrderId = orderId,
			CurrentWorkplaceId = sandingWorkplaceId
		});
		_context.Workplaces.Add(new Workplace
		{
			Id = sandingWorkplaceId,
			Name = "Шлифовка",
			Code = "SANDING",
			IsWorkplace = true
		});
		_context.NotificationEvents.Add(new NotificationEvent
		{
			Id = sandingEventId,
			EventCode = "SANDING_STARTED",
			Description = "Заказ взят в работу на шлифовке"
		});
		_context.NotificationSubscriptions.Add(new NotificationSubscription
		{
			Id = Guid.NewGuid(),
			EventId = sandingEventId,
			RoleId = Guid.NewGuid(),
			Severity = "Info",
			IsActive = true,
			CreatedAt = DateTime.UtcNow
		});
		_context.OrderFootprints.Add(new OrderFootprint
		{
			Id = Guid.NewGuid(),
			ProductionOrderId = productionOrderId,
			WorkplaceId = sandingWorkplaceId,
			Status = "active",
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		});
		await _context.SaveChangesAsync();

		// Act — завершаем шлифовку (Completed, не Active)
		await _service.CompleteOrderWorkplaceAsync(
			productionOrderId, sandingWorkplaceId, Guid.NewGuid(), "Завершено", "Test");

		// Assert — SANDING_STARTED не должен создаться (правило только для Active)
		var notifications = await _context.OrderNotifications
			.Where(n => n.EventId == sandingEventId)
			.ToListAsync();
		notifications.Should().BeEmpty();
	}
}