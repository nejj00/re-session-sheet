using Godot;

namespace RESessionSheet.UI.Sheet.Panels;

/// <summary>
/// Grip control at the start of an inventory row. Starts a drag carrying the row's item id;
/// InventoryItemList (the shared list container) does the actual reordering on drop.
/// </summary>
internal partial class InventoryDragHandle : Label
{
	/// <summary>
	/// Dictionary key for the dragged item's id. The payload is a Dictionary rather than a plain
	/// String so built-in controls that accept dropped text (LineEdit, and the LineEdit embedded in
	/// SpinBox) don't mistake our reorder drag for droppable text and swallow the drop themselves.
	/// </summary>
	public const string PayloadKey = "inventory_item_id";

	public required Guid ItemId { get; init; }
	public required Func<Control> BuildPreview { get; init; }

	public override Variant _GetDragData(Vector2 atPosition)
	{
		SetDragPreview(BuildPreview());
		return new Godot.Collections.Dictionary { [PayloadKey] = ItemId.ToString() };
	}

	internal static bool TryGetDraggedId(Variant data, out Guid draggedId)
	{
		draggedId = Guid.Empty;
		if (data.VariantType != Variant.Type.Dictionary)
		{
			return false;
		}

		var dict = data.AsGodotDictionary();
		return dict.TryGetValue(PayloadKey, out var idVariant) && Guid.TryParse(idVariant.AsString(), out draggedId);
	}
}
