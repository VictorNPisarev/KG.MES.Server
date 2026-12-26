using KG.MES.Main.Models;
using KG.MES.Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace KG.MES.Main.Pages;

[Authorize]
public partial class KantKatViewer
{
	[Inject] private KantKatXmlParser ParserService { get; set; } = null!;
	[Inject] private IJSRuntime JSRuntime { get; set; } = null!;
	[Inject] private ILogger<KantKatViewer> Logger { get; set; } = null!;

	private bool isLoading;
	private string? error;
	private string? loadedFileName;
	private List<KantKatItem> items = [];
	private string? search;

	private async Task TriggerFileInput()
	{
		await JSRuntime.InvokeVoidAsync("fileUtils.triggerFileInput", "kantkatXmlInput");
	}

	private async Task HandleFilesSelected(InputFileChangeEventArgs e)
	{
		var file = e.File;
		if (file == null) return;

		isLoading = true;
		error = null;
		items = [];
		loadedFileName = file.Name;
		StateHasChanged();

		try
		{
			const long maxFileSize = 50 * 1024 * 1024; // 50 MB
			if (file.Size > maxFileSize)
			{
				error = $"Файл превышает максимальный размер 50 МБ";
				return;
			}

			await using var stream = file.OpenReadStream(maxFileSize);
			using var ms = new MemoryStream();
			await stream.CopyToAsync(ms);
			ms.Position = 0;

			items = ParserService.Parse(ms, file.Name);
		}
		catch (Exception ex)
		{
			Logger.LogError(ex, "Ошибка разбора KANTKAT XML");
			error = ex.Message;
		}
		finally
		{
			isLoading = false;
			StateHasChanged();
		}
	}

	private void ClearAll()
	{
		items = [];
		error = null;
		loadedFileName = null;
		search = null;
	}

	private IEnumerable<KantKatItem> FilteredItems
	{
		get
		{
			if (string.IsNullOrWhiteSpace(search))
				return items;

			var s = search.Trim().ToLower();
			return items.Where(i =>
				(i.KanBezeichnung ?? "").ToLower().Contains(s) ||
				(i.KanKurzbezeichnung ?? "").ToLower().Contains(s) ||
				(i.KanHolzart ?? "").ToLower().Contains(s) ||
				(i.KanDrucktext ?? "").ToLower().Contains(s) ||
				i.KanId.ToString().Contains(s));
		}
	}
}
