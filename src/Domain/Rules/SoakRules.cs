namespace RESessionSheet.Domain.Rules;

/// <summary>
/// Confirmed from the rulebook's "Damage &amp; Health System" sheet's Healing section: the two Soak
/// tiers differ in both magnitude and duration, not just a flat effect scaled by a stack count.
/// </summary>
public static class SoakRules
{
	public static int DamageReduction(int soakAmount) => soakAmount switch
	{
		1 => 2,
		2 => 3,
		_ => 0,
	};

	public static int Turns(int soakAmount) => soakAmount switch
	{
		1 => 3,
		2 => 4,
		_ => 0,
	};
}
