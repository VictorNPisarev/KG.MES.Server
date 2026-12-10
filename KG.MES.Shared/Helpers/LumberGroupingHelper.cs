using KG.MES.Shared.Models.LumberImportModels;

namespace KG.MES.Shared.Helpers;

/// <summary>
/// Группировка сводных позиций по сечению (Name).
/// Типонезависимо: работает и для LumberSummaryItem, и для LumberCalculationItemDto.
/// </summary>
public static class LumberGroupingHelper
{
	/// <summary>
	/// Группирует позиции по имени сечения, сохраняя порядок.
	/// Одинаковые Name идут подряд (если входные данные отсортированы).
	/// </summary>
	public static List<LumberSummaryGroup> GroupByName<T>(
		IEnumerable<T> items,
		Func<T, string?> nameSelector,
		Func<T, LumberSummaryItem> mapper)
	{
		var groups = new List<LumberSummaryGroup>();
		LumberSummaryGroup? currentGroup = null;

		foreach (var item in items)
		{
			var name = nameSelector(item) ?? "—";

			if (currentGroup == null || currentGroup.SectionName != name)
			{
				currentGroup = new LumberSummaryGroup
				{
					SectionName = name
				};
				groups.Add(currentGroup);
			}

			currentGroup.Items.Add(mapper(item));
		}

		return groups;
	}
}