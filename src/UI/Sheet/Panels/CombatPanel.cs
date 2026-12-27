using Godot;
using RESessionSheet.App;
using RESessionSheet.Domain.Model;
using RESessionSheet.Domain.Rules;
using RESessionSheet.UI.Components;

namespace RESessionSheet.UI.Sheet.Panels;

/// <summary>
/// Health, Armor, Soak, Weapon/Ammo, and Action Points in one tab, since they're all read and
/// adjusted together during combat. Health is a flat Current/Max HP counter for now - the 14-box
/// wound track (see HealthTrack.ManualBoxes / WoundRules) was too buggy to keep wired up here, so
/// it's parked rather than deleted until it's ready to come back. Armor's CurrentHp and the Soak
/// buff are both tracked as simple manual counters (same V1 philosophy as Strain/Action Points)
/// rather than wired into an automatic damage-resolution pipeline, since no such pipeline exists
/// yet. Herb consumption reads real Inventory items, identified by name (case-insensitive "Green
/// Herb"/"Red Herb"/"Blue Herb"/"First Aid Spray") — a simple convention rather than a new schema
/// field, since Category/Name are already freeform — and spends HerbUseApCost AP per use. The
/// equipped weapon (the first Inventory item with Equipped=true and a Weapon category) shows its
/// fire modes, magazine, and attachments. Shoot/Swing spends AP (via WeaponRules.GetFireApCost,
/// which applies the weapon's installed-attachment overrides to the selected fire mode) and, for a
/// ranged weapon, magazine rounds - there's still no damage resolution, so this only tracks cost.
/// The First Shot checkbox picks between a fire mode's normal and first-shot AP cost (some weapons
/// are cheaper on the first shot and pricier to keep firing, others the reverse); it's cleared
/// automatically after a shot and set again by an AP reset or a reload. Reload itself draws from
/// reserve Ammo-category items - matched by name keyword the same way herbs are - and spends AP via
/// WeaponRules.GetReloadApCost.
/// </summary>
public partial class CombatPanel : FramedPanel
{
	private const string GreenHerbName = "Green Herb";
	private const string RedHerbName = "Red Herb";
	private const string BlueHerbName = "Blue Herb";
	private const string FirstAidSprayName = "First Aid Spray";

	private SpinBox _currentHpSpin = null!;
	private Label _maxHpLabel = null!;
	private SpinBox _strainSpin = null!;
	private Label _strainDamageLabel = null!;

	private OptionButton _armorTypeOption = null!;
	private SpinBox _armorCurrentSpin = null!;
	private Label _armorMaxLabel = null!;

	private OptionButton _soakAmountOption = null!;
	private SpinBox _soakTurnsSpin = null!;

	private Label _greenHerbLabel = null!;
	private Label _redHerbLabel = null!;
	private Label _blueHerbLabel = null!;
	private SpinBox _greenHerbCount = null!;
	private SpinBox _redHerbCount = null!;
	private SpinBox _blueHerbCount = null!;
	private Button _firstAidSprayButton = null!;
	private Label _herbStatusLabel = null!;

	private SpinBox _apCurrentSpin = null!;
	private SpinBox _apMaxSpin = null!;

	private Label _weaponNameLabel = null!;
	private VBoxContainer _fireSectionContainer = null!;
	private OptionButton _fireModeOption = null!;
	private CheckBox _firstShotCheckBox = null!;
	private Button _shootButton = null!;
	private VBoxContainer _ammoSectionContainer = null!;
	private SpinBox _magazineAmmoSpin = null!;
	private Label _magazineCapacityLabel = null!;
	private Label _reserveAmmoLabel = null!;
	private Button _reloadButton = null!;
	private Button _partialReloadButton = null!;
	private VBoxContainer _attachmentsContainer = null!;
	private Label _weaponStatusLabel = null!;

	private bool _isLoading;

	private const int HerbUseApCost = 2;

	private static readonly (string Action, string Cost)[] ApReferenceCosts =
	{
		("Movement", "2 AP per 10 ft"),
		("Parkour action (vault/roll/slide/jump)", "3 AP base, +1 AP per chained action"),
		("Healing (item use)", $"{HerbUseApCost} AP"),
		("Throwing a grenade", "3 AP"),
		("Reloading", "Weapon-dependent (see Weapon section above)"),
		("Attacking", "Weapon-dependent (see Weapon section above)"),
	};

	private static CharacterSheet Sheet => GameState.Instance.CurrentCharacter!.Sheet;

	public override void _Ready()
	{
		base._Ready();
		BuildUi();
		LoadFromCharacter();
		GameState.Instance.InventoryChanged += RefreshInventoryDependentUi;
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
		{
			GameState.Instance.InventoryChanged -= RefreshInventoryDependentUi;
		}
	}

	private void RefreshInventoryDependentUi()
	{
		RefreshHerbAvailability();
		RefreshWeaponSection();
	}

	private void BuildUi()
	{
		var scroll = new ScrollContainer
		{
			SizeFlagsVertical = SizeFlags.ExpandFill,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
		};
		Content.AddChild(scroll);

		var vbox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		vbox.AddThemeConstantOverride("separation", 12);
		scroll.AddChild(vbox);

		BuildHealthSection(vbox);
		vbox.AddChild(new HSeparator());
		BuildArmorAndSoakSection(vbox);
		vbox.AddChild(new HSeparator());
		BuildWeaponSection(vbox);
		vbox.AddChild(new HSeparator());
		BuildHerbSection(vbox);
		vbox.AddChild(new HSeparator());
		BuildActionPointsSection(vbox);
	}

	private void BuildHealthSection(VBoxContainer vbox)
	{
		vbox.AddChild(new Label { Text = "Health" });

		var healthRow = new HBoxContainer();
		healthRow.AddThemeConstantOverride("separation", 8);
		healthRow.AddChild(new Label { Text = "Current" });
		_currentHpSpin = new SpinBox { MinValue = 0, MaxValue = 999, Step = 1 };
		_currentHpSpin.ValueChanged += OnCurrentHpChanged;
		healthRow.AddChild(_currentHpSpin);

		healthRow.AddChild(new Label { Text = "/" });
		_maxHpLabel = new Label { Text = HealthTrack.BoxCount.ToString() };
		healthRow.AddChild(_maxHpLabel);
		vbox.AddChild(healthRow);

		var strainRow = new HBoxContainer();
		strainRow.AddThemeConstantOverride("separation", 12);
		strainRow.AddChild(new Label { Text = $"Strain (1 HP damage at {StrainRules.Max})" });
		_strainSpin = new SpinBox { MinValue = 0, MaxValue = StrainRules.Max, Step = 1 };
		_strainSpin.ValueChanged += OnStrainChanged;
		strainRow.AddChild(_strainSpin);
		vbox.AddChild(strainRow);

		_strainDamageLabel = new Label { Text = "" };
		vbox.AddChild(_strainDamageLabel);
	}

	private void BuildArmorAndSoakSection(VBoxContainer vbox)
	{
		vbox.AddChild(new Label { Text = "Armor" });

		var armorRow = new HBoxContainer();
		armorRow.AddThemeConstantOverride("separation", 8);

		_armorTypeOption = new OptionButton();
		foreach (ArmorType type in Enum.GetValues<ArmorType>())
		{
			_armorTypeOption.AddItem(type.ToString());
		}
		_armorTypeOption.ItemSelected += OnArmorTypeSelected;
		armorRow.AddChild(_armorTypeOption);

		armorRow.AddChild(new Label { Text = "HP" });
		_armorCurrentSpin = new SpinBox { MinValue = 0, MaxValue = 10, Step = 1 };
		_armorCurrentSpin.ValueChanged += OnArmorCurrentChanged;
		armorRow.AddChild(_armorCurrentSpin);

		_armorMaxLabel = new Label { Text = "/ 0" };
		armorRow.AddChild(_armorMaxLabel);

		var repairButton = new Button { Text = "Repair Armor" };
		repairButton.Pressed += OnRepairArmorPressed;
		armorRow.AddChild(repairButton);

		vbox.AddChild(armorRow);

		vbox.AddChild(new Label { Text = "Soak" });

		var soakRow = new HBoxContainer();
		soakRow.AddThemeConstantOverride("separation", 8);

		_soakAmountOption = new OptionButton();
		_soakAmountOption.AddItem("None");
		_soakAmountOption.AddItem("+1 (-2 dmg, 3 turns)");
		_soakAmountOption.AddItem("+2 (-3 dmg, 4 turns)");
		_soakAmountOption.ItemSelected += OnSoakAmountSelected;
		soakRow.AddChild(_soakAmountOption);

		soakRow.AddChild(new Label { Text = "Turns left" });
		_soakTurnsSpin = new SpinBox { MinValue = 0, MaxValue = 10, Step = 1 };
		_soakTurnsSpin.ValueChanged += OnSoakTurnsChanged;
		soakRow.AddChild(_soakTurnsSpin);

		var tickButton = new Button { Text = "Tick Turn" };
		tickButton.Pressed += OnSoakTickPressed;
		soakRow.AddChild(tickButton);

		vbox.AddChild(soakRow);
	}

	private void BuildWeaponSection(VBoxContainer vbox)
	{
		vbox.AddChild(new Label { Text = "Weapon" });

		_weaponNameLabel = new Label { Text = "No weapon equipped." };
		vbox.AddChild(_weaponNameLabel);

		_fireSectionContainer = new VBoxContainer();
		vbox.AddChild(_fireSectionContainer);

		var fireModeRow = new HBoxContainer();
		fireModeRow.AddThemeConstantOverride("separation", 8);
		fireModeRow.AddChild(new Label { Text = "Fire Mode" });
		_fireModeOption = new OptionButton();
		_fireModeOption.ItemSelected += OnFireModeSelected;
		fireModeRow.AddChild(_fireModeOption);
		_fireSectionContainer.AddChild(fireModeRow);

		var shootRow = new HBoxContainer();
		shootRow.AddThemeConstantOverride("separation", 8);
		_firstShotCheckBox = new CheckBox { Text = "First Shot" };
		_firstShotCheckBox.Toggled += OnFirstShotToggled;
		shootRow.AddChild(_firstShotCheckBox);
		_shootButton = new Button { Text = "Shoot" };
		_shootButton.Pressed += OnShootPressed;
		shootRow.AddChild(_shootButton);
		_fireSectionContainer.AddChild(shootRow);

		_ammoSectionContainer = new VBoxContainer();
		vbox.AddChild(_ammoSectionContainer);

		var ammoRow = new HBoxContainer();
		ammoRow.AddThemeConstantOverride("separation", 8);
		ammoRow.AddChild(new Label { Text = "Magazine" });
		_magazineAmmoSpin = new SpinBox { MinValue = 0, MaxValue = 0, Step = 1 };
		_magazineAmmoSpin.ValueChanged += OnMagazineAmmoChanged;
		ammoRow.AddChild(_magazineAmmoSpin);
		_magazineCapacityLabel = new Label { Text = "/ 0" };
		ammoRow.AddChild(_magazineCapacityLabel);
		_reloadButton = new Button { Text = "Reload" };
		_reloadButton.Pressed += OnReloadPressed;
		ammoRow.AddChild(_reloadButton);

		_partialReloadButton = new Button { Text = "Reload 1 Shell", Visible = false };
		_partialReloadButton.Pressed += OnPartialReloadPressed;
		ammoRow.AddChild(_partialReloadButton);
		_ammoSectionContainer.AddChild(ammoRow);

		_reserveAmmoLabel = new Label { Text = "" };
		_ammoSectionContainer.AddChild(_reserveAmmoLabel);

		_ammoSectionContainer.AddChild(new Label { Text = "Attachments" });
		_attachmentsContainer = new VBoxContainer();
		_ammoSectionContainer.AddChild(_attachmentsContainer);

		_weaponStatusLabel = new Label { Text = "" };
		vbox.AddChild(_weaponStatusLabel);
	}

	private void BuildHerbSection(VBoxContainer vbox)
	{
		vbox.AddChild(new Label { Text = "Herb Combos" });

		var herbRow = new HBoxContainer();
		herbRow.AddThemeConstantOverride("separation", 12);

		_greenHerbLabel = new Label { Text = "Green" };
		herbRow.AddChild(_greenHerbLabel);
		_greenHerbCount = new SpinBox { MinValue = 0, MaxValue = 3, Step = 1, CustomMinimumSize = new Vector2(60, 0) };
		herbRow.AddChild(_greenHerbCount);

		_redHerbLabel = new Label { Text = "Red" };
		herbRow.AddChild(_redHerbLabel);
		_redHerbCount = new SpinBox { MinValue = 0, MaxValue = 3, Step = 1, CustomMinimumSize = new Vector2(60, 0) };
		herbRow.AddChild(_redHerbCount);

		_blueHerbLabel = new Label { Text = "Blue" };
		herbRow.AddChild(_blueHerbLabel);
		_blueHerbCount = new SpinBox { MinValue = 0, MaxValue = 3, Step = 1, CustomMinimumSize = new Vector2(60, 0) };
		herbRow.AddChild(_blueHerbCount);

		var applyButton = new Button { Text = "Apply Herbs" };
		applyButton.Pressed += OnApplyHerbsPressed;
		herbRow.AddChild(applyButton);
		vbox.AddChild(herbRow);

		_firstAidSprayButton = new Button { Text = "Use First Aid Spray" };
		_firstAidSprayButton.Pressed += OnFirstAidSprayPressed;
		vbox.AddChild(_firstAidSprayButton);

		_herbStatusLabel = new Label { Text = "" };
		vbox.AddChild(_herbStatusLabel);
	}

	private void BuildActionPointsSection(VBoxContainer vbox)
	{
		vbox.AddChild(new Label { Text = "Action Points" });

		var grid = new GridContainer { Columns = 2 };
		grid.AddThemeConstantOverride("h_separation", 12);
		grid.AddThemeConstantOverride("v_separation", 6);
		vbox.AddChild(grid);

		grid.AddChild(new Label { Text = "Current" });
		_apCurrentSpin = new SpinBox { MinValue = 0, MaxValue = 999, Step = 1 };
		_apCurrentSpin.ValueChanged += OnApCurrentChanged;
		grid.AddChild(_apCurrentSpin);

		grid.AddChild(new Label { Text = "Max" });
		_apMaxSpin = new SpinBox { MinValue = 1, MaxValue = 999, Step = 1 };
		_apMaxSpin.ValueChanged += OnApMaxChanged;
		grid.AddChild(_apMaxSpin);

		var resetButton = new Button { Text = "Reset to Max" };
		resetButton.Pressed += OnApResetPressed;
		vbox.AddChild(resetButton);

		vbox.AddChild(new Label { Text = "AP Reference" });

		var refGrid = new GridContainer { Columns = 2 };
		refGrid.AddThemeConstantOverride("h_separation", 16);
		refGrid.AddThemeConstantOverride("v_separation", 4);
		vbox.AddChild(refGrid);

		foreach (var (action, cost) in ApReferenceCosts)
		{
			refGrid.AddChild(new Label { Text = action });
			refGrid.AddChild(new Label { Text = cost });
		}
	}

	private void LoadFromCharacter()
	{
		_isLoading = true;
		var sheet = Sheet;

		_currentHpSpin.MaxValue = sheet.Health.MaxHp;
		_currentHpSpin.Value = sheet.Health.CurrentHp;
		_maxHpLabel.Text = sheet.Health.MaxHp.ToString();
		_strainSpin.Value = sheet.Strain.Value;

		_armorTypeOption.Selected = (int)sheet.Health.Armor.Type;
		int armorMax = ArmorRules.MaxHp(sheet.Health.Armor.Type);
		_armorCurrentSpin.MaxValue = armorMax;
		_armorCurrentSpin.Value = sheet.Health.Armor.CurrentHp;
		_armorMaxLabel.Text = $"/ {armorMax}";

		_soakAmountOption.Selected = sheet.Soak.Amount;
		_soakTurnsSpin.Value = sheet.Soak.TurnsRemaining;

		RefreshHerbAvailability();
		RefreshWeaponSection();

		_apCurrentSpin.Value = sheet.Ap.Current;
		_apMaxSpin.Value = sheet.Ap.Max;

		_isLoading = false;
	}

	/// <summary>Catalog-linked items store their real name in the catalog, not in Name (which is
	/// blank for them) - resolve whichever one actually applies before matching by name.</summary>
	private static string EffectiveName(InventoryItem item) =>
		item.CatalogId != null
			? GameState.Instance.ItemCatalog.Find(item.CatalogId)?.Name ?? item.Name
			: item.Name;

	private static int CountItem(string name) =>
		Sheet.Inventory.Items
			.Where(i => string.Equals(EffectiveName(i).Trim(), name, StringComparison.OrdinalIgnoreCase))
			.Sum(i => i.Quantity);

	/// <summary>Non-catalog-linked items keep whatever Category the player typed; catalog items
	/// resolve it from the shared definition, same convention as EffectiveName.</summary>
	private static InventoryCategory EffectiveCategory(InventoryItem item) =>
		item.CatalogId != null
			? GameState.Instance.ItemCatalog.Find(item.CatalogId)?.Category ?? item.Category
			: item.Category;

	/// <summary>Only catalog-linked items carry WeaponStats - a freeform "Weapon" category item
	/// has no combat stats to show beyond its equipped/name.</summary>
	private static WeaponStats? ResolveWeaponStats(InventoryItem item) =>
		item.CatalogId != null ? GameState.Instance.ItemCatalog.Find(item.CatalogId)?.Weapon : null;

	/// <summary>If more than one weapon is marked Equipped, the first one in inventory order wins
	/// - V1 doesn't model separate weapon slots.</summary>
	private static InventoryItem? FindEquippedWeapon() =>
		Sheet.Inventory.Items.FirstOrDefault(i => i.Equipped && EffectiveCategory(i) == InventoryCategory.Weapon);

	private static string AmmoKeyword(AmmoType type) => type switch
	{
		AmmoType.Pistol => "Pistol",
		AmmoType.Shotgun => "Shotgun",
		AmmoType.Smg => "SMG",
		AmmoType.Sniper => "Sniper",
		AmmoType.Magnum => "Magnum",
		_ => "",
	};

	private static int CountReserveAmmo(AmmoType type)
	{
		string keyword = AmmoKeyword(type);
		if (string.IsNullOrEmpty(keyword))
		{
			return 0;
		}

		return Sheet.Inventory.Items
			.Where(i => EffectiveCategory(i) == InventoryCategory.Ammo)
			.Where(i => EffectiveName(i).Contains(keyword, StringComparison.OrdinalIgnoreCase))
			.Sum(i => i.Quantity);
	}

	private static void ConsumeReserveAmmo(AmmoType type, int count)
	{
		string keyword = AmmoKeyword(type);
		var items = Sheet.Inventory.Items;
		int remaining = count;
		for (int i = items.Count - 1; i >= 0 && remaining > 0; i--)
		{
			if (EffectiveCategory(items[i]) != InventoryCategory.Ammo ||
				!EffectiveName(items[i]).Contains(keyword, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			int take = Math.Min(remaining, items[i].Quantity);
			items[i].Quantity -= take;
			remaining -= take;
			if (items[i].Quantity <= 0)
			{
				items.RemoveAt(i);
			}
		}
	}

	private void RefreshWeaponSection()
	{
		foreach (Node child in _attachmentsContainer.GetChildren())
		{
			child.QueueFree();
		}

		var weaponItem = FindEquippedWeapon();
		if (weaponItem == null)
		{
			_weaponNameLabel.Text = "No weapon equipped.";
			_fireSectionContainer.Visible = false;
			_ammoSectionContainer.Visible = false;
			return;
		}

		_weaponNameLabel.Text = $"Equipped: {EffectiveName(weaponItem)}";

		var stats = ResolveWeaponStats(weaponItem);
		if (stats == null || stats.FireModes.Count == 0)
		{
			_weaponNameLabel.Text += " (no combat stats available for this item)";
			_fireSectionContainer.Visible = false;
			_ammoSectionContainer.Visible = false;
			return;
		}

		_fireSectionContainer.Visible = true;

		weaponItem.SelectedFireModeIndex = Math.Clamp(weaponItem.SelectedFireModeIndex, 0, stats.FireModes.Count - 1);

		_isLoading = true;
		_fireModeOption.Clear();
		foreach (var fireMode in stats.FireModes)
		{
			_fireModeOption.AddItem(fireMode.Name);
		}
		_fireModeOption.Selected = weaponItem.SelectedFireModeIndex;
		_firstShotCheckBox.ButtonPressed = weaponItem.FirstShot;
		_isLoading = false;

		_shootButton.Text = stats.AmmoType == AmmoType.None ? "Swing" : "Shoot";

		foreach (var attachment in stats.CompatibleAttachments)
		{
			var checkbox = new CheckBox
			{
				Text = attachment.Name,
				ButtonPressed = weaponItem.EquippedAttachments.Contains(attachment.Id),
			};
			string attachmentId = attachment.Id;
			checkbox.Toggled += pressed => OnAttachmentToggled(attachmentId, pressed);
			_attachmentsContainer.AddChild(checkbox);
		}

		if (stats.AmmoType == AmmoType.None)
		{
			_ammoSectionContainer.Visible = false;
			return;
		}

		_ammoSectionContainer.Visible = true;
		_partialReloadButton.Visible = stats.ReloadCostIsPerRound;

		int capacity = WeaponRules.GetMagazineCapacity(stats, weaponItem.EquippedAttachments);
		weaponItem.MagazineAmmo = Math.Min(weaponItem.MagazineAmmo, capacity);

		_isLoading = true;
		_magazineAmmoSpin.MaxValue = capacity;
		_magazineAmmoSpin.Value = weaponItem.MagazineAmmo;
		_isLoading = false;
		_magazineCapacityLabel.Text = $"/ {capacity}";

		int reserve = CountReserveAmmo(stats.AmmoType);
		_reserveAmmoLabel.Text = $"{stats.AmmoType} ammo in reserve: {reserve}";
	}

	private void OnMagazineAmmoChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		var weaponItem = FindEquippedWeapon();
		if (weaponItem == null)
		{
			return;
		}

		weaponItem.MagazineAmmo = (int)value;
		GameState.Instance.NotifyInventoryChanged();
	}

	private void OnAttachmentToggled(string attachmentId, bool pressed)
	{
		var weaponItem = FindEquippedWeapon();
		if (weaponItem == null)
		{
			return;
		}

		if (pressed)
		{
			if (!weaponItem.EquippedAttachments.Contains(attachmentId))
			{
				weaponItem.EquippedAttachments.Add(attachmentId);
			}
		}
		else
		{
			weaponItem.EquippedAttachments.Remove(attachmentId);
		}

		GameState.Instance.NotifyInventoryChanged();
	}

	private void OnFireModeSelected(long index)
	{
		if (_isLoading)
		{
			return;
		}

		var weaponItem = FindEquippedWeapon();
		if (weaponItem == null)
		{
			return;
		}

		weaponItem.SelectedFireModeIndex = (int)index;
		GameState.Instance.NotifyInventoryChanged();
	}

	private void OnFirstShotToggled(bool pressed)
	{
		if (_isLoading)
		{
			return;
		}

		var weaponItem = FindEquippedWeapon();
		if (weaponItem == null)
		{
			return;
		}

		weaponItem.FirstShot = pressed;
		GameState.Instance.NotifyInventoryChanged();
	}

	/// <summary>Spends AP (and, for a ranged weapon, magazine rounds) for the weapon's currently
	/// selected fire mode. There's no automated damage resolution - this only tracks the AP/ammo
	/// cost, same V1 philosophy as the rest of this tab. After firing, First Shot is cleared (the
	/// next shot is a follow-up) until an AP reset or reload sets it again.</summary>
	private void OnShootPressed()
	{
		var weaponItem = FindEquippedWeapon();
		var stats = weaponItem != null ? ResolveWeaponStats(weaponItem) : null;
		if (weaponItem == null || stats == null || stats.FireModes.Count == 0)
		{
			return;
		}

		int fireModeIndex = Math.Clamp(weaponItem.SelectedFireModeIndex, 0, stats.FireModes.Count - 1);
		var fireMode = stats.FireModes[fireModeIndex];

		int roundsConsumed = 0;
		if (stats.AmmoType != AmmoType.None)
		{
			roundsConsumed = fireMode.ConsumesFullMagazine ? weaponItem.MagazineAmmo : fireMode.RoundsPerUse;
			if (roundsConsumed <= 0)
			{
				_weaponStatusLabel.Text = fireMode.ConsumesFullMagazine
					? "Magazine is empty."
					: "Not enough ammo in the magazine for this fire mode.";
				return;
			}

			if (!fireMode.ConsumesFullMagazine && weaponItem.MagazineAmmo < roundsConsumed)
			{
				_weaponStatusLabel.Text = "Not enough ammo in the magazine for this fire mode.";
				return;
			}
		}

		int apCost = WeaponRules.GetFireApCost(fireMode, weaponItem.EquippedAttachments, weaponItem.FirstShot);

		if (apCost > Sheet.Ap.Current)
		{
			_weaponStatusLabel.Text = $"Not enough AP for {fireMode.Name} ({apCost} AP needed, {Sheet.Ap.Current} available).";
			return;
		}

		if (stats.AmmoType != AmmoType.None)
		{
			weaponItem.MagazineAmmo -= roundsConsumed;
		}

		Sheet.Ap.Current -= apCost;
		weaponItem.FirstShot = false;

		string roundsNote = roundsConsumed > 0 ? $", {roundsConsumed} round(s) fired" : "";
		_weaponStatusLabel.Text = $"{fireMode.Name}: {apCost} AP{roundsNote}.";

		LoadFromCharacter();
		FlashControl(_apCurrentSpin);
		GameState.Instance.NotifyApChanged();
		GameState.Instance.NotifyInventoryChanged();
	}

	private void OnReloadPressed() => PerformReload(roundsRequested: int.MaxValue);

	/// <summary>Only shown for ReloadCostIsPerRound weapons (shotguns) - lets the player load a
	/// single shell instead of topping off the whole magazine in one action.</summary>
	private void OnPartialReloadPressed() => PerformReload(roundsRequested: 1);

	private void PerformReload(int roundsRequested)
	{
		var weaponItem = FindEquippedWeapon();
		var stats = weaponItem != null ? ResolveWeaponStats(weaponItem) : null;
		if (weaponItem == null || stats == null || stats.AmmoType == AmmoType.None)
		{
			return;
		}

		int capacity = WeaponRules.GetMagazineCapacity(stats, weaponItem.EquippedAttachments);
		int roundsNeeded = Math.Min(roundsRequested, Math.Max(0, capacity - weaponItem.MagazineAmmo));
		if (roundsNeeded <= 0)
		{
			_weaponStatusLabel.Text = "Magazine is already full.";
			return;
		}

		int reserve = CountReserveAmmo(stats.AmmoType);
		int roundsToLoad = Math.Min(roundsNeeded, reserve);
		if (roundsToLoad <= 0)
		{
			_weaponStatusLabel.Text = "No reserve ammo to reload with.";
			return;
		}

		int apCost = WeaponRules.GetReloadApCost(stats, weaponItem.EquippedAttachments, roundsToLoad);

		if (apCost > Sheet.Ap.Current)
		{
			_weaponStatusLabel.Text = $"Not enough AP to reload ({apCost} AP needed, {Sheet.Ap.Current} available).";
			return;
		}

		ConsumeReserveAmmo(stats.AmmoType, roundsToLoad);
		weaponItem.MagazineAmmo += roundsToLoad;
		Sheet.Ap.Current -= apCost;
		weaponItem.FirstShot = true;

		string partialNote = roundsToLoad < roundsNeeded ? " (reserve ran out)" : "";
		_weaponStatusLabel.Text = $"Reloaded {roundsToLoad} round(s) for {apCost} AP{partialNote}.";

		LoadFromCharacter();
		FlashControl(_apCurrentSpin);
		GameState.Instance.NotifyApChanged();
		GameState.Instance.NotifyInventoryChanged();
	}

	private void RefreshHerbAvailability()
	{
		int green = CountItem(GreenHerbName);
		int red = CountItem(RedHerbName);
		int blue = CountItem(BlueHerbName);
		int sprays = CountItem(FirstAidSprayName);

		_greenHerbLabel.Text = $"Green ({green} available)";
		_greenHerbCount.MaxValue = Math.Min(3, green);
		_greenHerbCount.Editable = green > 0;
		if (green <= 0)
		{
			_greenHerbCount.Value = 0;
		}
		else if (_greenHerbCount.Value > green)
		{
			_greenHerbCount.Value = green;
		}

		_redHerbLabel.Text = $"Red ({red} available)";
		_redHerbCount.MaxValue = Math.Min(3, red);
		_redHerbCount.Editable = red > 0;
		if (red <= 0)
		{
			_redHerbCount.Value = 0;
		}
		else if (_redHerbCount.Value > red)
		{
			_redHerbCount.Value = red;
		}

		_blueHerbLabel.Text = $"Blue ({blue} available)";
		_blueHerbCount.MaxValue = Math.Min(3, blue);
		_blueHerbCount.Editable = blue > 0;
		if (blue <= 0)
		{
			_blueHerbCount.Value = 0;
		}
		else if (_blueHerbCount.Value > blue)
		{
			_blueHerbCount.Value = blue;
		}

		_firstAidSprayButton.Text = $"Use First Aid Spray ({sprays})";
		_firstAidSprayButton.Disabled = sprays <= 0;
	}

	private void OnApplyHerbsPressed()
	{
		int greenCount = (int)_greenHerbCount.Value;
		int redCount = (int)_redHerbCount.Value;
		int blueCount = (int)_blueHerbCount.Value;

		var colors = new List<HerbColor>();
		colors.AddRange(Enumerable.Repeat(HerbColor.Green, greenCount));
		colors.AddRange(Enumerable.Repeat(HerbColor.Red, redCount));
		colors.AddRange(Enumerable.Repeat(HerbColor.Blue, blueCount));

		var effect = HerbRecipes.Resolve(colors);
		if (effect == null)
		{
			_herbStatusLabel.Text = "That combination doesn't match a known herb recipe.";
			return;
		}

		if (HerbUseApCost > Sheet.Ap.Current)
		{
			_herbStatusLabel.Text = $"Not enough AP to apply herbs ({HerbUseApCost} AP needed, {Sheet.Ap.Current} available).";
			return;
		}

		ConsumeHerb(GreenHerbName, greenCount);
		ConsumeHerb(RedHerbName, redCount);
		ConsumeHerb(BlueHerbName, blueCount);

		ApplyHerbEffect(effect);
		Sheet.Ap.Current -= HerbUseApCost;

		_greenHerbCount.Value = 0;
		_redHerbCount.Value = 0;
		_blueHerbCount.Value = 0;

		LoadFromCharacter();
		FlashControl(_apCurrentSpin);
		GameState.Instance.NotifyHealthChanged();
		GameState.Instance.NotifyApChanged();
		GameState.Instance.NotifyInventoryChanged();
	}

	private void ApplyHerbEffect(HerbEffect effect)
	{
		var sheet = Sheet;
		if (effect.HpHealed > 0)
		{
			sheet.Health.CurrentHp = Math.Min(sheet.Health.MaxHp, sheet.Health.CurrentHp + effect.HpHealed);
		}

		if (effect.StrainHealed > 0)
		{
			sheet.Strain.Value = Math.Max(0, sheet.Strain.Value - effect.StrainHealed);
		}

		if (effect.SoakAmount > 0)
		{
			sheet.Soak.Amount = effect.SoakAmount;
			sheet.Soak.TurnsRemaining = SoakRules.Turns(effect.SoakAmount);
		}

		var parts = new List<string>();
		if (effect.HpHealed > 0)
		{
			parts.Add($"+{effect.HpHealed} HP");
		}

		if (effect.StrainHealed > 0)
		{
			parts.Add($"+{effect.StrainHealed} Strain healed");
		}

		if (effect.SoakAmount > 0)
		{
			parts.Add($"Soak +{effect.SoakAmount} (-{SoakRules.DamageReduction(effect.SoakAmount)} dmg) for {SoakRules.Turns(effect.SoakAmount)} turns");
		}

		if (effect.GrantsPoisonImmunity)
		{
			parts.Add("Poison Immunity (not tracked — apply manually in combat)");
		}

		_herbStatusLabel.Text = "Applied: " + string.Join(", ", parts);
	}

	private void OnFirstAidSprayPressed()
	{
		if (CountItem(FirstAidSprayName) <= 0)
		{
			return;
		}

		if (HerbUseApCost > Sheet.Ap.Current)
		{
			_herbStatusLabel.Text = $"Not enough AP to use First Aid Spray ({HerbUseApCost} AP needed, {Sheet.Ap.Current} available).";
			return;
		}

		ConsumeHerb(FirstAidSprayName, 1);
		Sheet.Health.CurrentHp = Sheet.Health.MaxHp;
		Sheet.Strain.Value = 0;
		Sheet.Soak.Amount = 0;
		Sheet.Soak.TurnsRemaining = 0;
		Sheet.Ap.Current -= HerbUseApCost;

		_herbStatusLabel.Text = "First Aid Spray used — all wounds and Strain cleared.";
		LoadFromCharacter();
		FlashControl(_apCurrentSpin);
		GameState.Instance.NotifyHealthChanged();
		GameState.Instance.NotifyApChanged();
		GameState.Instance.NotifyInventoryChanged();
	}

	private static void ConsumeHerb(string name, int count)
	{
		var items = Sheet.Inventory.Items;
		int remaining = count;
		for (int i = items.Count - 1; i >= 0 && remaining > 0; i--)
		{
			if (!string.Equals(EffectiveName(items[i]).Trim(), name, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			int take = Math.Min(remaining, items[i].Quantity);
			items[i].Quantity -= take;
			remaining -= take;
			if (items[i].Quantity <= 0)
			{
				items.RemoveAt(i);
			}
		}
	}

	private void OnStrainChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		var target = StrainRules.SetStrain(Sheet.Health, Sheet.Strain, (int)value);
		LoadFromCharacter();
		GameState.Instance.NotifyHealthChanged();

		switch (target)
		{
			case StrainDamageTarget.Armor:
				_strainDamageLabel.Text = "Strain maxed out — 1 damage absorbed by armor.";
				FlashControl(_armorCurrentSpin);
				break;
			case StrainDamageTarget.Health:
				_strainDamageLabel.Text = "Strain maxed out — 1 damage taken to health.";
				FlashControl(_currentHpSpin);
				break;
			default:
				_strainDamageLabel.Text = "";
				break;
		}
	}

	private void OnCurrentHpChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		Sheet.Health.CurrentHp = (int)value;
		GameState.Instance.NotifyHealthChanged();
	}

	private static void FlashControl(Control control)
	{
		control.Modulate = new Color(1f, 0.35f, 0.35f);
		var tween = control.CreateTween();
		tween.TweenProperty(control, "modulate", Colors.White, 0.6);
	}

	private void OnArmorTypeSelected(long index)
	{
		if (_isLoading)
		{
			return;
		}

		var type = (ArmorType)index;
		Sheet.Health.Armor.Type = type;
		Sheet.Health.Armor.CurrentHp = ArmorRules.MaxHp(type);
		LoadFromCharacter();
		GameState.Instance.NotifyHealthChanged();
	}

	private void OnArmorCurrentChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		Sheet.Health.Armor.CurrentHp = (int)value;
		GameState.Instance.NotifyHealthChanged();
	}

	private void OnRepairArmorPressed()
	{
		Sheet.Health.Armor.CurrentHp = ArmorRules.MaxHp(Sheet.Health.Armor.Type);
		LoadFromCharacter();
		GameState.Instance.NotifyHealthChanged();
	}

	private void OnSoakAmountSelected(long index)
	{
		if (_isLoading)
		{
			return;
		}

		int amount = (int)index;
		Sheet.Soak.Amount = amount;
		Sheet.Soak.TurnsRemaining = SoakRules.Turns(amount);
		LoadFromCharacter();
		GameState.Instance.NotifyHealthChanged();
	}

	private void OnSoakTurnsChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		Sheet.Soak.TurnsRemaining = (int)value;
		GameState.Instance.NotifyHealthChanged();
	}

	private void OnSoakTickPressed()
	{
		var soak = Sheet.Soak;
		if (soak.TurnsRemaining > 0)
		{
			soak.TurnsRemaining--;
		}

		if (soak.TurnsRemaining <= 0)
		{
			soak.Amount = 0;
			soak.TurnsRemaining = 0;
		}

		LoadFromCharacter();
		GameState.Instance.NotifyHealthChanged();
	}

	private void OnApCurrentChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		Sheet.Ap.Current = (int)value;
		GameState.Instance.NotifyApChanged();
	}

	private void OnApMaxChanged(double value)
	{
		if (_isLoading)
		{
			return;
		}

		Sheet.Ap.Max = (int)value;
		GameState.Instance.NotifyApChanged();
	}

	private void OnApResetPressed()
	{
		Sheet.Ap.Current = Sheet.Ap.Max;

		var weaponItem = FindEquippedWeapon();
		if (weaponItem != null)
		{
			weaponItem.FirstShot = true;
		}

		LoadFromCharacter();
		GameState.Instance.NotifyApChanged();
		GameState.Instance.NotifyInventoryChanged();
	}
}
