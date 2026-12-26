using RESessionSheet.Domain.Model;

namespace RESessionSheet.Domain.Rules;

/// <summary>Where a Strain-overflow damage tick actually landed, so the UI can flash/announce it.</summary>
public enum StrainDamageTarget
{
	None,
	Armor,
	Health
}

/// <summary>
/// Strain is capped at 10: reaching it costs 1 HP and resets Strain to 0, rather than letting it
/// accumulate past that point. That HP loss is absorbed by equipped armor first, same as any other
/// damage, and only reaches the player's own HP once the armor's pool is empty.
/// </summary>
public static class StrainRules
{
	public const int Max = 10;

	public static StrainDamageTarget SetStrain(HealthTrack health, Strain strain, int newValue)
	{
		if (newValue < Max)
		{
			strain.Value = Math.Max(0, newValue);
			return StrainDamageTarget.None;
		}

		strain.Value = 0;

		if (health.Armor.CurrentHp > 0)
		{
			health.Armor.CurrentHp--;
			return StrainDamageTarget.Armor;
		}

		health.CurrentHp = Math.Max(0, health.CurrentHp - 1);
		return StrainDamageTarget.Health;
	}
}
