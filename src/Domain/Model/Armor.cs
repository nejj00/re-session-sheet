namespace RESessionSheet.Domain.Model;

public enum ArmorType
{
	None,
	Light,
	Medium,
	Heavy
}

/// <summary>
/// Equipped armor's own HP pool - separate from, and absorbed before, the wound track (tracked
/// manually by the player during combat, same V1 philosophy as Strain/Action Points). Once
/// CurrentHp reaches 0 the armor's bonus is spent until repaired back to Rules.ArmorRules.MaxHp.
/// </summary>
public class Armor
{
	public ArmorType Type { get; set; } = ArmorType.None;
	public int CurrentHp { get; set; }
}
