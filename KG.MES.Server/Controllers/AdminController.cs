using KG.MES.Server.Services.Interfaces;
using KG.MES.Shared.Constants;
using KG.MES.Shared.Models.Dto;
using KG.MES.Shared.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KG.MES.Server.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = $"{RoleCodes.Admin},{RoleCodes.Advanced}")]
//[Authorize(Roles = "Admin,User")]
public partial class AdminController : BaseController
{
	//-------------------------
	//POST
	//-------------------------

	//[HttpPost("licenses")]
	[HttpPost("licenses/create")]
	public Task<IActionResult> CreateLicense([FromBody] CreateLicenseRequestDto request)
		=> CreateLicenseHandler(request);

	[HttpPost("licenses/{licenseId}/revoke")]
	public Task<IActionResult> RevokeLicense(Guid licenseId, [FromBody] RevokeLicenseRequestDto? request)
		=> RevokeLicenseHandler(licenseId, request);

	[HttpPost("licenses/{licenseId}/activate")]
	public Task<IActionResult> ActivateLicense(Guid licenseId)
		=> ActivateLicenseHandler(licenseId);

	[HttpPost("licenses/{licenseId}/extend")]
	public Task<IActionResult> ExtendLicense(Guid licenseId, [FromBody] ExtendLicenseRequestDto request)
		=> ExtendLicenseHandler(licenseId, request);

	[HttpPost("users")]
	[HttpPost("users/create")]
	public Task<IActionResult> CreateUser([FromBody] CreateUserRequestDto request)
		=> CreateUserHandler(request);

	[HttpPost("users/{userId}/block")]
	public Task<IActionResult> BlockUser(Guid userId)
		=> BlockUserHandler(userId);

	[HttpPost("users/{userId}/unblock")]
	public Task<IActionResult> UnblockUser(Guid userId)
		=> UnblockUserHandler(userId);

	[HttpPost("users/{userId}/resetPassword")]
	public Task<IActionResult> ResetUserPassword(Guid userId)
		=> ResetUserPasswordHandler(userId);

	[HttpPost("users/{userId}/setRole")]
	public Task<IActionResult> SetUserRole(Guid userId, [FromBody] SetRoleRequestDto request)
		=> SetUserRoleHandler(userId, request);

	[HttpPost("users/{userId}/approve")]
	public Task<IActionResult> ApproveUser(Guid userId) => ApproveUserHandler(userId);

	[HttpPost("users/{userId}/revoke-approval")]
	public Task<IActionResult> RevokeUserApproval(Guid userId) => RevokeUserApprovalHandler(userId);

	//-------------------------
	//GET
	//-------------------------


	[HttpGet("licenses")]
	public Task<IActionResult> GetLicenses([FromQuery] int page = 1, [FromQuery] int limit = 50,
			[FromQuery] string? search = null, [FromQuery] LicenseType? type = null, [FromQuery] bool? isActive = null)
		=> GetLicensesHandler(page, limit, search, type, isActive);

	[HttpGet("licenses/{licenseId}")]
	public Task<IActionResult> GetLicenseById(Guid licenseId)
		=> GetLicenseByIdHandler(licenseId);

	[HttpGet("licenses/{licenseId}/devices")]
	public Task<IActionResult> GetLicenseDevices(Guid licenseId)
		=> GetLicenseDevicesHandler(licenseId);

	[HttpGet("users")]
	public Task<IActionResult> GetUsers([FromQuery] int page = 1, [FromQuery] int limit = 50, [FromQuery] string? search = null)
		=> GetUsersHandler(page, limit, search);

	[HttpGet("users/{userId}")]
	public Task<IActionResult> GetUserById(Guid userId)
		=> GetUserByIdHandler(userId);

	[HttpGet("roles")]
	public Task<IActionResult> GetRoles()
		=> GetRolesHandler();

	//---- Notifications ----
	[HttpGet("notifications/subscriptions")]
	public Task<IActionResult> GetSubscriptions() => GetSubscriptionsHandler();

	[HttpPost("notifications/subscriptions")]
	public Task<IActionResult> CreateSubscription([FromBody] NotificationSubscribeRequestDto dto) => CreateSubscriptionHandler(dto);

	[HttpPost("notifications/subscriptions/{id}/toggle")]
	public Task<IActionResult> ToggleSubscription(Guid id) => ToggleSubscriptionHandler(id);

	[HttpDelete("notifications/subscriptions/{id}")]
	public Task<IActionResult> DeleteSubscription(Guid id) => DeleteSubscriptionHandler(id);

	[HttpGet("notifications/events")]
	public Task<IActionResult> GetEvents() => GetEventsHandler();

	[HttpPut("notifications/subscriptions/{id}")]
	public Task<IActionResult> UpdateSubscription(Guid id, [FromBody] UpdateSubscriptionRequestDto dto)
	=> UpdateSubscriptionHandler(id, dto);
}