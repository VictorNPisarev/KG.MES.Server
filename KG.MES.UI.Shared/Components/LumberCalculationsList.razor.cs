using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Models.LumberImportModels;
using KG.MES.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace KG.MES.UI.Shared.Components;

[Authorize(Roles = "Admin")]
public partial class LumberCalculationsList
{
	[Inject] private ProductionApiService ApiService { get; set; } = null!;
	[Inject] private NavigationManager NavManager { get; set; } = null!;
	[Inject] private ILogger<LumberCalculationsList> Logger { get; set; } = null!;
	[Inject] private LumberImportStateService StateService { get; set; } = null!;

	private PaginatedResponse<LumberCalculationListItemDto> calculations = new();
	private bool isLoading;
	private int currentPage = 1;
	private int pageSize = 20;
	string debugMessage = string.Empty;
	private Guid? selectedCalculationId;

	private List<LumberSummaryGroup> LumberSummaryGroups => StateService.GetLumberSummaryGrouped();
	private List<LumberSummaryGroup> BeadSummaryGroups => StateService.GetGlazingBeadSummaryGrouped();



	protected override async Task OnInitializedAsync()
	{
		debugMessage = "OnInitializedAsync";
		await LoadCalculations();
	}

	private async Task LoadCalculations()
	{
		isLoading = true;
		StateHasChanged();

		try
		{
			calculations = await ApiService.GetLumberCalculationsAsync(currentPage, pageSize);
			if (calculations == null || calculations.Data == null)
			{
				calculations = new PaginatedResponse<LumberCalculationListItemDto>();
				debugMessage = "⚠️ API вернул пустой ответ";
			}
			else if (calculations.Data.Count == 0)
			{
				debugMessage = "ℹ️ Список пуст (в БД нет сохранённых заданий)";
			}
			else
			{
				//debugMessage = string.Empty; // Убираем отладку при успехе
			}
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "Ошибка загрузки списка заданий на брус");
			debugMessage = $"isLoading = {isLoading} :: Ошибка загрузки списка заданий на брус";
			calculations = new PaginatedResponse<LumberCalculationListItemDto>();
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task GoToPage(int page)
	{
		if (page < 1 || page > calculations.TotalPages) return;

		currentPage = page;
		await LoadCalculations();
	}

	private void OpenCalculation(Guid id)
	{
		selectedCalculationId = id;
		StateHasChanged();
	}

	private void CloseCalculation()
	{
		selectedCalculationId = null;
		StateHasChanged();
	}

	private List<int> GetPageNumbers()
	{
		var pages = new List<int>();
		var start = Math.Max(1, calculations.Page - 2);
		var end = Math.Min(calculations.TotalPages, calculations.Page + 2);

		for (int i = start; i <= end; i++)
			pages.Add(i);

		return pages;
	}

	private string FormatPeriod(LumberCalculationListItemDto dto)
	{
		if (dto.ProductionPeriodStart == null && dto.ProductionPeriodEnd == null)
			return "—";

		var start = dto.ProductionPeriodStart?.ToString("dd.MM.yyyy") ?? "…";
		var end = dto.ProductionPeriodEnd?.ToString("dd.MM.yyyy") ?? "…";

		return $"{start} — {end}";
	}
}
