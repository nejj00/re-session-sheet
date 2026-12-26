using Godot;

namespace RESessionSheet.UI.Sheet.Panels;

/// <summary>
/// Houses the inventory's item rows and owns all drag-and-drop reorder detection. The insertion
/// point is computed purely from the cursor's vertical position among the rows, rather than from
/// whichever specific child control is under it, so a drop lands correctly whether the cursor is
/// over an edit box, a label, or the empty gap between rows (those gaps aren't hit-testable on
/// their own - VBoxContainer defaults to MouseFilter.Ignore - so this container must be, to catch
/// them). Also owns moving the shared red insertion-line indicator while dragging.
/// </summary>
internal partial class InventoryItemList : VBoxContainer
{
	public required ColorRect DropIndicator { get; init; }
	public required Action<Guid, int> OnReordered { get; init; }

	public override bool _CanDropData(Vector2 atPosition, Variant data)
	{
		if (!InventoryDragHandle.TryGetDraggedId(data, out _))
		{
			return false;
		}

		ShowIndicatorAt(ComputeInsertIndex(atPosition.Y));
		return true;
	}

	public override void _DropData(Vector2 atPosition, Variant data)
	{
		if (!InventoryDragHandle.TryGetDraggedId(data, out var draggedId))
		{
			return;
		}

		OnReordered.Invoke(draggedId, ComputeInsertIndex(atPosition.Y));
	}

	private List<Control> GetRows()
	{
		var rows = new List<Control>();
		foreach (Node child in GetChildren())
		{
			if (child != DropIndicator && child is Control control)
			{
				rows.Add(control);
			}
		}
		return rows;
	}

	private int ComputeInsertIndex(float localY)
	{
		var rows = GetRows();
		for (int i = 0; i < rows.Count; i++)
		{
			if (localY < rows[i].Position.Y + rows[i].Size.Y / 2f)
			{
				return i;
			}
		}
		return rows.Count;
	}

	private void ShowIndicatorAt(int insertIndex)
	{
		var rows = GetRows();
		int rawIndex = insertIndex < rows.Count ? rows[insertIndex].GetIndex() : GetChildCount();
		if (DropIndicator.GetIndex() < rawIndex)
		{
			rawIndex--;
		}

		MoveChild(DropIndicator, rawIndex);
		DropIndicator.Visible = true;
	}
}
