using Godot;
using RESessionSheet.App;
using RESessionSheet.Domain.Model;
using RESessionSheet.UI.Components;

namespace RESessionSheet.UI.Sheet.Panels;

/// <summary>
/// A structured item list, hybrid mode: items can be picked from the shared ItemCatalog (Name/
/// Category/shape/icon derived live from the catalog entry, so catalog edits stay in sync) or
/// added as freeform one-offs (fully editable, matching the old V1 behavior). Grid-related fields
/// on InventoryItem/ItemDefinition exist for the future V2 grid inventory but aren't exposed here.
/// Item identity is always by Guid, never list position.
/// </summary>
public partial class InventoryPanel : FramedPanel
{
	private InventoryItemList _itemsContainer = null!;
	private OptionButton _catalogPicker = null!;
	private ColorRect _dropIndicator = null!;

	private static CharacterSheet Sheet => GameState.Instance.CurrentCharacter!.Sheet;
	private static IReadOnlyList<ItemDefinition> CatalogItems => GameState.Instance.ItemCatalog.Items;

	public override void _Ready()
	{
		base._Ready();
		BuildUi();
		RefreshItems();
		GameState.Instance.InventoryChanged += RefreshItems;
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
		{
			GameState.Instance.InventoryChanged -= RefreshItems;
		}
	}

	private void BuildUi()
	{
		var vbox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		vbox.AddThemeConstantOverride("separation", 10);
		Content.AddChild(vbox);

		vbox.AddChild(new Label { Text = "Inventory" });

		var scroll = new ScrollContainer
		{
			SizeFlagsVertical = SizeFlags.ExpandFill,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
		};
		vbox.AddChild(scroll);

		// Lives permanently in _itemsContainer (RefreshItems skips freeing it) so it survives
		// list rebuilds; hidden controls take no layout space, so it's a no-op until shown.
		_dropIndicator = new ColorRect
		{
			Color = new Color(0.72f, 0.16f, 0.16f),
			CustomMinimumSize = new Vector2(0, 3),
			Visible = false,
			MouseFilter = MouseFilterEnum.Ignore,
		};

		_itemsContainer = new InventoryItemList
		{
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			// Containers default to Ignore, which would make the empty gaps between rows
			// (and other unclaimed space) invisible to drag-and-drop hit-testing; Stop makes this
			// container itself a valid drop target there, which is what InventoryItemList relies on
			// to catch drops that don't land on any particular row control.
			MouseFilter = MouseFilterEnum.Stop,
			DropIndicator = _dropIndicator,
			OnReordered = OnItemReordered,
		};
		_itemsContainer.AddThemeConstantOverride("separation", 10);
		scroll.AddChild(_itemsContainer);
		_itemsContainer.AddChild(_dropIndicator);

		vbox.AddChild(new HSeparator());

		var catalogRow = new HBoxContainer();
		catalogRow.AddThemeConstantOverride("separation", 8);

		_catalogPicker = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		foreach (var def in CatalogItems)
		{
			_catalogPicker.AddItem(def.Name);
		}
		catalogRow.AddChild(_catalogPicker);

		var addFromCatalogButton = new Button { Text = "Add from Catalog" };
		addFromCatalogButton.Pressed += OnAddFromCatalogPressed;
		catalogRow.AddChild(addFromCatalogButton);
		vbox.AddChild(catalogRow);

		var addButton = new Button { Text = "Add Freeform Item" };
		addButton.Pressed += OnAddItemPressed;
		vbox.AddChild(addButton);
	}

	private void RefreshItems()
	{
		foreach (Node child in _itemsContainer.GetChildren())
		{
			if (child != _dropIndicator)
			{
				child.QueueFree();
			}
		}

		foreach (var item in Sheet.Inventory.Items)
		{
			_itemsContainer.AddChild(BuildItemRow(item));
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationDragEnd)
		{
			_dropIndicator.Visible = false;
		}
	}

	private Control BuildItemRow(InventoryItem item)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 8);
		row.CustomMinimumSize = new Vector2(0, 40);

		string? catalogDisplayName = item.CatalogId != null
			? GameState.Instance.ItemCatalog.Find(item.CatalogId)?.Name
			: null;
		string displayNameForDrag = catalogDisplayName ?? (string.IsNullOrEmpty(item.Name) ? "(unnamed item)" : item.Name);
		row.AddChild(new InventoryDragHandle
		{
			ItemId = item.Id,
			BuildPreview = () => BuildDragPreview(displayNameForDrag, item.Quantity),
			Text = "☰",
			TooltipText = "Drag to reorder",
			MouseFilter = MouseFilterEnum.Stop,
			MouseDefaultCursorShape = CursorShape.Move,
			CustomMinimumSize = new Vector2(24, 0),
			HorizontalAlignment = HorizontalAlignment.Center,
		});

		if (item.CatalogId != null)
		{
			var catalogEntry = GameState.Instance.ItemCatalog.Find(item.CatalogId);
			string displayName = catalogEntry?.Name ?? $"Unknown item ({item.CatalogId})";
			string categoryText = catalogEntry?.Category.ToString() ?? "?";

			row.AddChild(new Label { Text = displayName, CustomMinimumSize = new Vector2(140, 0) });
			row.AddChild(new Label { Text = categoryText, CustomMinimumSize = new Vector2(100, 0) });
		}
		else
		{
			var name = new LineEdit { Text = item.Name, PlaceholderText = "Name", CustomMinimumSize = new Vector2(140, 0) };
			name.TextChanged += t => { item.Name = t; SaveInventory(); };
			row.AddChild(name);

			var category = new OptionButton { CustomMinimumSize = new Vector2(100, 0) };
			foreach (InventoryCategory cat in Enum.GetValues<InventoryCategory>())
			{
				category.AddItem(cat.ToString());
			}
			category.Selected = (int)item.Category;
			category.ItemSelected += i => { item.Category = (InventoryCategory)i; SaveInventory(); };
			row.AddChild(category);
		}

		var quantity = new SpinBox { MinValue = 0, MaxValue = 999, Step = 1, Value = item.Quantity, CustomMinimumSize = new Vector2(70, 0) };
		quantity.ValueChanged += v => { item.Quantity = (int)v; SaveInventory(); };
		row.AddChild(quantity);

		var equipped = new CheckBox { Text = "Equipped", ButtonPressed = item.Equipped };
		equipped.Toggled += v => { item.Equipped = v; SaveInventory(); };
		row.AddChild(equipped);

		var notes = new LineEdit { Text = item.Notes, PlaceholderText = "Notes", SizeFlagsHorizontal = SizeFlags.ExpandFill };
		notes.TextChanged += t => { item.Notes = t; SaveInventory(); };
		row.AddChild(notes);

		var remove = new Button { Text = "Remove" };
		remove.Pressed += () => OnRemoveItemPressed(item);
		row.AddChild(remove);

		return row;
	}

	private static Control BuildDragPreview(string displayName, int quantity)
	{
		// A translucent "ghost" of the row that follows the cursor while dragging; a scaled-down
		// summary rather than a clone of the real row, since the real row's live editable controls
		// (LineEdit, SpinBox, etc.) wouldn't read as a snapshot.
		var panel = new PanelContainer { Modulate = new Color(1, 1, 1, 0.65f) };

		var hbox = new HBoxContainer();
		hbox.AddThemeConstantOverride("separation", 8);
		hbox.AddChild(new Label { Text = "☰" });
		hbox.AddChild(new Label { Text = displayName });
		hbox.AddChild(new Label { Text = $"x{quantity}" });
		panel.AddChild(hbox);

		return panel;
	}

	private void OnAddFromCatalogPressed()
	{
		int selectedIndex = _catalogPicker.Selected;
		if (selectedIndex < 0 || selectedIndex >= CatalogItems.Count)
		{
			return;
		}

		var def = CatalogItems[selectedIndex];
		Sheet.Inventory.Items.Add(new InventoryItem { CatalogId = def.Id, Quantity = 1 });
		RefreshItems();
		SaveInventory();
	}

	private void OnAddItemPressed()
	{
		Sheet.Inventory.Items.Add(new InventoryItem { Name = "" });
		RefreshItems();
		SaveInventory();
	}

	private void OnRemoveItemPressed(InventoryItem item)
	{
		Sheet.Inventory.Items.Remove(item);
		RefreshItems();
		SaveInventory();
	}

	private void OnItemReordered(Guid draggedId, int insertIndex)
	{
		var items = Sheet.Inventory.Items;
		int draggedIndex = items.FindIndex(i => i.Id == draggedId);
		if (draggedIndex < 0)
		{
			return;
		}

		// insertIndex is a position among the rows as currently displayed (dragged item included);
		// once it's removed, every following index shifts down by one.
		int adjustedIndex = insertIndex > draggedIndex ? insertIndex - 1 : insertIndex;
		if (adjustedIndex == draggedIndex)
		{
			return;
		}

		var dragged = items[draggedIndex];
		items.RemoveAt(draggedIndex);
		items.Insert(adjustedIndex, dragged);

		RefreshItems();
		SaveInventory();
	}

	private static void SaveInventory() => GameState.Instance.NotifyInventoryChanged();
}
