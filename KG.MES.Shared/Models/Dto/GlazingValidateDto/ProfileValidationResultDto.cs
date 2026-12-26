using System.Text.Json.Serialization;

namespace KG.MES.Shared.Models.Dto.Glazing;

public class ProfileValidationResultDto
{
	[JsonPropertyName("profileCode")]
	public string ProfileCode { get; set; } = string.Empty;

	[JsonPropertyName("profileName")]
	public string ProfileName { get; set; } = string.Empty;

	[JsonPropertyName("status")]
	public string Status { get; set; } = "Ok"; // Ok, Warning, NoWarranty, Error

	[JsonPropertyName("message")]
	public List<ValidationMessageDto> Messages { get; set; } = [];
}
