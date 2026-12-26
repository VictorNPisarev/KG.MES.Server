using KG.MES.Shared.Models.Dto.Glazing;
using KG.MES.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;

namespace KG.MES.UI.Shared.Components;

public partial class GlazingValidator : ComponentBase
{
	[Inject] private ProductionApiService ApiService { get; set; } = null!;
	[Inject] private ILogger<GlazingValidator> Logger { get; set; } = null!;

	private string activeTab = "maxdim";
	private bool isLoading;

	// --- Validate ---
	private string validateFormula = "4-14-4";
	private int validateWidth = 1000;
	private int validateHeight = 1000;
	private int validateChambers = 1;
	private ValidateResponse? validateResult;
	private string? validateError;

	// --- Recommend ---
	private int recommendWidth = 1000;
	private int recommendHeight = 1000;
	private int recommendChambers = 1;
	private RecommendResponse? recommendResult;
	private string? recommendError;

	// --- Max Dimensions ---
	private string maxDimFormula = "4-14-4";
	private MaxDimensionsResponse? maxDimResult;
	private string? maxDimError;

	// --- Min Specs ---
	private int minSpecWidth = 1000;
	private int minSpecHeight = 1000;
	private int minSpecChambers = 1;
	private MinSpecsResponse? minSpecResult;
	private string? minSpecError;

	private async Task RunValidate()
	{
		validateError = null;
		validateResult = null;

		if (validateWidth <= 0 || validateHeight <= 0)
		{
			validateError = "Ширина и высота должны быть больше 0";
			return;
		}

		if (string.IsNullOrWhiteSpace(validateFormula))
		{
			validateError = "Укажите формулу стеклопакета";
			return;
		}

		isLoading = true;
		StateHasChanged();

		try
		{
			var request = new ValidateRequest
			{
				Formula = validateFormula.Trim(),
				WidthMm = validateWidth,
				HeightMm = validateHeight,
				//ChambersCount = validateChambers,
				ShapeType = "RECTANGLE",
				SupplierCodes = null
			};

			validateResult = await ApiService.ValidateGlazingAsync(request);

			if (validateResult == null)
				validateError = "Сервис проверки недоступен или вернул ошибку";
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "Ошибка проверки стеклопакета");
			validateError = ex.Message;
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task RunRecommend()
	{
		recommendError = null;
		recommendResult = null;

		if (recommendWidth <= 0 || recommendHeight <= 0)
		{
			recommendError = "Ширина и высота должны быть больше 0";
			return;
		}

		if (recommendChambers <= 0)
		{
			recommendError = "Число камер должно быть больше 0";
			return;
		}

		isLoading = true;
		StateHasChanged();

		try
		{
			var request = new RecommendRequest
			{
				WidthMm = recommendWidth,
				HeightMm = recommendHeight,
				ChambersCount = recommendChambers,
				SupplierCodes = null
			};

			recommendResult = await ApiService.RecommendGlazingAsync(request);

			if (recommendResult == null)
				recommendError = "Сервис рекомендаций недоступен или вернул ошибку";
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "Ошибка получения рекомендаций");
			recommendError = ex.Message;
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task RunMaxDimensions()
	{
		maxDimError = null;
		maxDimResult = null;

		if (string.IsNullOrWhiteSpace(maxDimFormula))
		{
			maxDimError = "Укажите формулу стеклопакета";
			return;
		}

		isLoading = true;
		StateHasChanged();

		try
		{
			var request = new MaxDimensionsRequest
			{
				Formula = maxDimFormula.Trim(),
				SupplierCodes = null
			};

			maxDimResult = await ApiService.GetGlazingMaxDimensionsAsync(request);

			if (maxDimResult == null)
				maxDimError = "Сервис недоступен или вернул ошибку";
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "Ошибка расчёта макс. габаритов");
			maxDimError = ex.Message;
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private async Task RunMinSpecs()
	{
		minSpecError = null;
		minSpecResult = null;

		if (minSpecWidth <= 0 || minSpecHeight <= 0)
		{
			minSpecError = "Ширина и высота должны быть больше 0";
			return;
		}

		if (minSpecChambers <= 0)
		{
			minSpecError = "Число камер должно быть больше 0";
			return;
		}

		isLoading = true;
		StateHasChanged();

		try
		{
			var request = new MinSpecsRequest
			{
				WidthMm = minSpecWidth,
				HeightMm = minSpecHeight,
				ChambersCount = minSpecChambers,
				SupplierCodes = null
			};

			minSpecResult = await ApiService.GetGlazingMinSpecsAsync(request);

			if (minSpecResult == null)
				minSpecError = "Сервис недоступен или вернул ошибку";
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "Ошибка расчёта мин. толщин");
			minSpecError = ex.Message;
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private string GetStatusColor(string? status) => status switch
	{
		"Ok" => "success",
		"Warning" => "warning",
		"NoWarranty" => "danger",
		"Error" => "danger",
		_ => "secondary"
	};

	private string GetSeverityColor(string severity) => severity switch
	{
		"Error" => "danger",
		"Warning" => "warning",
		"NoWarranty" => "danger",
		_ => "info"
	};

	private string GetCategoryDisplayName(string category) => category switch
	{
		"RAW" => "Сырое",
		"TEMPERED" => "Закаленное",
		"TRIPLEX" => "Триплекс",
		_ => category
	};
}