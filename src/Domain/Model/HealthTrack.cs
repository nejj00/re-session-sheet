namespace RESessionSheet.Domain.Model;

/// <summary>
/// The 7-tier wound track. Each tier occupies 2 boxes (14 boxes total).
/// </summary>
public enum WoundTier
{
	Bruised,
	Hurt,
	Injured,
	Wounded,
	Mauled,
	Crippled,
	Incapacitated
}

public class HealthTrack
{
	public const int BoxCount = 14;
	public const int BoxesPerTier = 2;

	/// <summary>
	/// Player-marked ticks, authoritative. Index 0..13, two boxes per WoundTier in tier order.
	/// The strain-derived overlay (see WoundRules.GetEffectiveBoxes) is computed on read and
	/// never stored here, so it can never desync from Strain.Value.
	/// Unused by CombatPanel for now (see CurrentHp/MaxHp) since the box track was too buggy to
	/// ship as-is - kept here, with WoundRules untouched, so the box system can be wired back in
	/// later without re-deriving it.
	/// </summary>
	public bool[] ManualBoxes { get; set; } = new bool[BoxCount];

	/// <summary>Flat HP counter - the temporary stand-in for the wound track above.</summary>
	public int CurrentHp { get; set; } = BoxCount;

	public int MaxHp { get; set; } = BoxCount;

	/// <summary>Equipped armor and its own HP pool - see Armor.cs for how it's used.</summary>
	public Armor Armor { get; set; } = new();
}
