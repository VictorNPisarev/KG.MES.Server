using KG.MES.Shared.Model.Enums;

namespace KG.MES.Shared.Constants;

/// <summary>
/// Правила: (код участка, статус) → событие уведомления.
/// Одно место для добавления новых участковых уведомлений.
/// </summary>
public static class WorkplaceNotificationRules
{
	private static readonly Dictionary<(string Code, string Status), NotificationEventType> Rules = new()
	{
		[(WorkplaceCodes.Sanding, OrderStatus.WorkplaceStatus.Active)] = NotificationEventType.SandingStarted,

		// Будущие правила — добавлять сюда:
		// [(WorkplaceCodes.Sanding, OrderStatus.WorkplaceStatus.Completed)] = NotificationEventType.SandingCompleted,
		// [(WorkplaceCodes.Cutting, OrderStatus.WorkplaceStatus.Active)] = NotificationEventType.CuttingStarted,
		// [(WorkplaceCodes.Painting, "trouble")] = NotificationEventType.PaintingTrouble,
	};

	/// <summary>
	/// Возвращает событие для указанной пары (участок, статус), или null если правила нет.
	/// </summary>
	public static NotificationEventType? GetEvent(string? workplaceCode, string? status)
	{
		if (string.IsNullOrEmpty(workplaceCode) || string.IsNullOrEmpty(status))
			return null;

		return Rules.TryGetValue((workplaceCode, status), out var eventType) ? eventType : null;
	}
}