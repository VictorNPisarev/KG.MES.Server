using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ValidationMessageDto
{
	[JsonPropertyName("code")]
	public string Code { get; set; } = string.Empty;

	[JsonPropertyName("severity")]
	public string Severity { get; set; } = "Info"; // Info, Warning, NoWarranty, Error

	[JsonPropertyName("text")]
	public string Text { get; set; } = string.Empty;
}
