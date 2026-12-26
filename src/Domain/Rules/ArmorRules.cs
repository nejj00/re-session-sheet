using RESessionSheet.Domain.Model;

namespace RESessionSheet.Domain.Rules;

/// <summary>
/// Confirmed from the rulebook's "Damage &amp; Health System" sheet's Armor Types section.
/// Light/Medium/Heavy only - the sheet's 4th "Special" (Juggernaut suit) tier is out of scope here.
/// </summary>
public static class ArmorRules
{
	public static int MaxHp(ArmorType type) => type switch
	{
		ArmorType.Light => 1,
		ArmorType.Medium => 2,
		ArmorType.Heavy => 3,
		_ => 0,
	};
}
