namespace RESessionSheet.Domain.Model;

/// <summary>
/// Temporary damage-negation buff granted by certain herb combos (see Rules.HerbRecipes /
/// Rules.SoakRules for the exact amount-to-effect mapping). Amount 0 means no active Soak.
/// Tracked manually, same as Strain/Armor - there's no combat-turn engine to tick it down
/// automatically yet.
/// </summary>
public class SoakStatus
{
	public int Amount { get; set; }
	public int TurnsRemaining { get; set; }
}
