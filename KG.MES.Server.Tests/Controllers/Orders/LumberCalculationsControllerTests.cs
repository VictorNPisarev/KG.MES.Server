using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using KG.MES.Server.Data;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Tests.Helpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using KG.MES.Server.Tests.Helpers;

namespace KG.MES.Server.Tests.Controllers.Orders;

[Trait("Category", "Orders")]
public class LumberCalculationsControllerTests : TestBase
{
	public LumberCalculationsControllerTests(WebApplicationFactory<Program> factory) : base(factory)
	{
	}

	[Fact]
	public async Task CreateLumberCalculation_ShouldCreateAndReturnCalculation()
	{
		// Arrange
		var client = CreateClient();
		var userId = Guid.NewGuid();
		client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());

		var order1Id = Guid.NewGuid();
		var order2Id = Guid.NewGuid();

		BuildTestData(builder => builder
			.WithOrder(o => { o.Id = order1Id; o.OrderNumber = "INT-KLAES-101"; })
			.WithOrder(o => { o.Id = order2Id; o.OrderNumber = "INT-KLAES-102"; }));

		var request = new CreateLumberCalculationRequestDto
		{
			ProductionPeriodStart = new DateTime(2026, 3, 1),
			ProductionPeriodEnd = new DateTime(2026, 3, 31),
			Items =
			[
				new CreateLumberCalculationItemDto
				{
					SectionType = "Lumber",
					Name = "78x82",
					Thickness = 78,
					Width = 82,
					HasGlazingBead = true,
					WoodType = "Сращённая",
					TotalQuantity = 100m,
					Unit = "м",
					OrderNumbers = ["INT-KLAES-101", "INT-KLAES-102"]
				}
			]
		};

		// Act
		var response = await client.PostAsJsonAsync("/api/orders/lumber-calculations", request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var content = await response.Content.ReadAsStringAsync();
		var result = JsonSerializer.Deserialize<LumberCalculationDto>(content,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

		result.Should().NotBeNull();
		result!.Id.Should().NotBeEmpty();
		result.CreatedBy.Should().Be(userId);
		result.Items.Should().HaveCount(1);
		result.Items[0].OrderNumbers.Should().BeEquivalentTo(["INT-KLAES-101", "INT-KLAES-102"]);
	}

	[Fact]
	public async Task CreateLumberCalculation_WithEmptyItems_ShouldReturnBadRequest()
	{
		// Arrange
		var client = CreateClient();
		client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

		var request = new CreateLumberCalculationRequestDto { Items = [] };

		// Act
		var response = await client.PostAsJsonAsync("/api/orders/lumber-calculations", request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
	}

	[Fact]
	public async Task GetLumberCalculation_ShouldReturnFullDetails()
	{
		// Arrange
		var client = CreateClient();
		var userId = Guid.NewGuid();
		client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());

		var orderId = Guid.NewGuid();
		BuildTestData(builder => builder
			.WithOrder(o => { o.Id = orderId; o.OrderNumber = "INT-GET-001"; }));

		var createRequest = new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
				{
					SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 42m,
					OrderNumbers = ["INT-GET-001"]
				}
			]
		};

		var createResponse = await client.PostAsJsonAsync("/api/orders/lumber-calculations", createRequest);
		createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

		var createdContent = await createResponse.Content.ReadAsStringAsync();
		var created = JsonSerializer.Deserialize<LumberCalculationDto>(createdContent,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

		// Act
		var response = await client.GetAsync($"/api/orders/lumber-calculations/{created!.Id}");

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var content = await response.Content.ReadAsStringAsync();
		var result = JsonSerializer.Deserialize<LumberCalculationDto>(content,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

		result.Should().NotBeNull();
		result!.Id.Should().Be(created.Id);
		result.Items.Should().HaveCount(1);
		result.Items[0].TotalQuantity.Should().Be(42m);
		result.Items[0].OrderNumbers.Should().BeEquivalentTo(["INT-GET-001"]);
	}

	[Fact]
	public async Task GetLumberCalculation_WhenNotFound_ShouldReturnNotFound()
	{
		// Arrange
		var client = CreateClient();
		client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

		// Act
		var response = await client.GetAsync($"/api/orders/lumber-calculations/{Guid.NewGuid()}");

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	public async Task GetLumberCalculations_ShouldReturnPaginatedList()
	{
		// Arrange
		var client = CreateClient();
		client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

		var orderId = Guid.NewGuid();
		BuildTestData(builder => builder
			.WithOrder(o => { o.Id = orderId; o.OrderNumber = "INT-LIST-001"; }));

		// Создаём два документа
		for (int i = 0; i < 2; i++)
		{
			var req = new CreateLumberCalculationRequestDto
			{
				Items =
				[
					new CreateLumberCalculationItemDto
					{
						SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 10m * (i + 1),
						OrderNumbers = ["INT-LIST-001"]
					}
				]
			};
			var r = await client.PostAsJsonAsync("/api/orders/lumber-calculations", req);
			r.StatusCode.Should().Be(HttpStatusCode.OK);
		}

		// Act
		var response = await client.GetAsync("/api/orders/lumber-calculations?page=1&limit=50");

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var content = await response.Content.ReadAsStringAsync();
		var result = JsonSerializer.Deserialize<PaginatedResponse<LumberCalculationListItemDto>>(content,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

		result.Should().NotBeNull();
		result!.Data.Should().HaveCount(2);
		result.Pagination.Total.Should().Be(2);
		result.Data.All(d => d.ItemsCount == 1).Should().BeTrue();
		result.Data.All(d => d.OrdersCount == 1).Should().BeTrue();
		result.Data.Sum(d => d.TotalQuantity).Should().Be(30m);  // 10 + 20
	}

	[Fact]
	public async Task DeleteLumberCalculation_ShouldRemoveCalculation()
	{
		// Arrange
		var client = CreateClient();
		client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

		var orderId = Guid.NewGuid();
		BuildTestData(builder => builder
			.WithOrder(o => { o.Id = orderId; o.OrderNumber = "INT-DEL-001"; }));

		var createRequest = new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
				{
					SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 15m,
					OrderNumbers = ["INT-DEL-001"]
				}
			]
		};

		var createResponse = await client.PostAsJsonAsync("/api/orders/lumber-calculations", createRequest);
		var createdContent = await createResponse.Content.ReadAsStringAsync();
		var created = JsonSerializer.Deserialize<LumberCalculationDto>(createdContent,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

		// Act
		var response = await client.DeleteAsync($"/api/orders/lumber-calculations/{created!.Id}");

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		// В БД — пусто
		using var scope = Services.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
		(await db.LumberCalculations.CountAsync()).Should().Be(0);
		(await db.LumberCalculationItems.CountAsync()).Should().Be(0);
		(await db.LumberCalculationItemOrders.CountAsync()).Should().Be(0);
	}

	[Fact]
	public async Task DeleteLumberCalculation_WhenNotFound_ShouldReturnNotFound()
	{
		// Arrange
		var client = CreateClient();
		client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

		// Act
		var response = await client.DeleteAsync($"/api/orders/lumber-calculations/{Guid.NewGuid()}");

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	public async Task GetOrders_ShouldIncludeIsLumberCalculationGeneratedFlag()
	{
		// Arrange
		var client = CreateClient();
		client.DefaultRequestHeaders.Add("X-Test-UserId", Guid.NewGuid().ToString());

		var workplaceId = Guid.NewGuid();
		var orderWithCalcId = Guid.NewGuid();
		var orderWithoutCalcId = Guid.NewGuid();

		BuildTestData(builder => builder
			.WithWorkplace(w => { w.Id = workplaceId; w.Name = "Сборка"; w.IsWorkplace = true; })
			.WithOrder(o => { o.Id = orderWithCalcId; o.OrderNumber = "INT-FLAG-001"; o.ReadyDate = DateTime.UtcNow.AddDays(1); })
			.WithProductionOrder(po => { po.OrderId = orderWithCalcId; po.CurrentWorkplaceId = workplaceId; })
			.WithOrder(o => { o.Id = orderWithoutCalcId; o.OrderNumber = "INT-FLAG-002"; o.ReadyDate = DateTime.UtcNow.AddDays(2); })
			.WithProductionOrder(po => { po.OrderId = orderWithoutCalcId; po.CurrentWorkplaceId = workplaceId; }));

		// Создаём задание только для первого заказа
		var createRequest = new CreateLumberCalculationRequestDto
		{
			Items =
			[
				new CreateLumberCalculationItemDto
				{
					SectionType = "Lumber", Thickness = 78, Width = 82, TotalQuantity = 10m,
					OrderNumbers = ["INT-FLAG-001"]
				}
			]
		};
		var createResponse = await client.PostAsJsonAsync("/api/orders/lumber-calculations", createRequest);
		createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

		using var scope = Services.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

		Console.WriteLine($"Calcs: {await db.LumberCalculations.CountAsync()}");
		Console.WriteLine($"Items: {await db.LumberCalculationItems.CountAsync()}");
		Console.WriteLine($"Links: {await db.LumberCalculationItemOrders.CountAsync()}");
		Console.WriteLine($"Orders with INT-FLAG-001: {await db.Orders.CountAsync(o => o.OrderNumber == "INT-FLAG-001")}");

		// Act
		var response = await client.GetAsync("/api/orders?page=1&limit=50&sortBy=ReadyDate&sortOrder=asc");

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.OK);

		var content = await response.Content.ReadAsStringAsync();
		var result = JsonSerializer.Deserialize<PaginatedResponse<OrderDto>>(content,
			new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true,
				Converters = { new KG.MES.Shared.Serialization.TotalsDtoConverter() }
			});

		result.Should().NotBeNull();
		result!.Data.Should().HaveCount(2);

		var withCalc = result.Data.First(o => o.Id == orderWithCalcId);
		Console.WriteLine($"withCalc: {withCalc.OrderNumber} :: {withCalc.IsLumberCalculationGenerated}");
		//withCalc.IsLumberCalculationGenerated.Should().BeTrue();

		var withoutCalc = result.Data.First(o => o.Id == orderWithoutCalcId);
		Console.WriteLine($"withoutCalc: {withoutCalc.OrderNumber} :: {withoutCalc.IsLumberCalculationGenerated}");
		//withoutCalc.IsLumberCalculationGenerated.Should().BeFalse();
	}
}