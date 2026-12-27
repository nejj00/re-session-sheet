namespace RESessionSheet.Domain.Model;

public enum AmmoType
{
	None,
	Pistol,
	Shotgun,
	Smg,
	Sniper,
	Magnum
}

/// <summary>Override values applied to a FireMode's AP cost when the matching attachment is
/// installed. Null means no change. Scoped to the fire mode (not the whole weapon) because the
/// same attachment can affect different fire modes differently - e.g. a Stock discounts a sniper
/// rifle's follow-up shot but makes an SMG's first burst free.</summary>
public class FireModeAttachmentEffect
{
	public int? ApCostOverride { get; set; }
	public int? FirstShotApCostOverride { get; set; }
}

/// <summary>A selectable way to fire/swing a weapon, with a real AP cost rather than just display
/// text. ApCost is the steady-state (follow-up) cost per use; FirstShotApCost, when set, is the
/// cost used instead while the weapon's First Shot flag is checked - some weapons are cheaper on
/// the first shot and pricier to keep firing (e.g. a shotgun's first shell vs. its semi-auto
/// follow-ups), others are the reverse (e.g. a bolt-action sniper's aimed first shot vs. cycling
/// the bolt for a follow-up).</summary>
public class FireMode
{
	public string Name { get; set; } = "";
	public int ApCost { get; set; }
	public int? FirstShotApCost { get; set; }

	/// <summary>Rounds consumed from the magazine per use. Ignored for a melee weapon (AmmoType
	/// None) and when ConsumesFullMagazine is set.</summary>
	public int RoundsPerUse { get; set; } = 1;

	/// <summary>True for a "dump the mag" full-auto mode - consumes whatever's currently loaded
	/// (not a fixed count), since that amount depends on which magazine attachment is installed.</summary>
	public bool ConsumesFullMagazine { get; set; }

	/// <summary>Keyed by WeaponAttachment.Id.</summary>
	public Dictionary<string, FireModeAttachmentEffect> AttachmentEffects { get; set; } = new();
}

/// <summary>An installable modification, identified by a freeform id (e.g. "extended-magazine"),
/// matched against InventoryItem.EquippedAttachments on a specific owned weapon instance.</summary>
public class WeaponAttachment
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
}

/// <summary>Override values applied when the matching attachment is installed. Null means no
/// change from the weapon's base stat. Modeled as direct replacement values rather than add/
/// subtract deltas because that's how the rulebook states every attachment's effect (e.g. "reload
/// becomes 1 AP per shell with the side saddle"), not as a delta from the base number.</summary>
public class WeaponAttachmentEffect
{
	public int? MagazineCapacityOverride { get; set; }
	public int? ReloadApCostOverride { get; set; }
}

/// <summary>Catalog-level combat stats for a weapon. AmmoType.None (the default) means the weapon
/// doesn't use ammo/reload at all (melee) - FireModes may still be set for its swing cost.</summary>
public class WeaponStats
{
	public AmmoType AmmoType { get; set; } = AmmoType.None;
	public int MagazineCapacity { get; set; }

	/// <summary>Base AP cost to reload - see ReloadCostIsPerRound for how it's applied.</summary>
	public int ReloadApCost { get; set; }

	/// <summary>True for weapons the rulebook charges per round reloaded (shotguns); false for a
	/// flat cost to swap in a full magazine regardless of how many rounds were missing.</summary>
	public bool ReloadCostIsPerRound { get; set; }

	public List<FireMode> FireModes { get; set; } = new();
	public List<WeaponAttachment> CompatibleAttachments { get; set; } = new();

	/// <summary>Keyed by WeaponAttachment.Id.</summary>
	public Dictionary<string, WeaponAttachmentEffect> AttachmentEffects { get; set; } = new();
}
