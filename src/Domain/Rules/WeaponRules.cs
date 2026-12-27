using RESessionSheet.Domain.Model;

namespace RESessionSheet.Domain.Rules;

/// <summary>
/// Computes a weapon's effective magazine capacity and reload AP cost given which of its
/// compatible attachments are currently installed. Centralized here (rather than in the UI) so an
/// attachment's effect only needs to be looked up once per weapon, in WeaponStats.AttachmentEffects.
/// </summary>
public static class WeaponRules
{
	public static int GetMagazineCapacity(WeaponStats weapon, IEnumerable<string> equippedAttachments)
	{
		int capacity = weapon.MagazineCapacity;
		foreach (string id in equippedAttachments)
		{
			if (weapon.AttachmentEffects.TryGetValue(id, out var effect) && effect.MagazineCapacityOverride.HasValue)
			{
				capacity = effect.MagazineCapacityOverride.Value;
			}
		}

		return capacity;
	}

	/// <summary>
	/// AP cost to reload. When ReloadCostIsPerRound is set, this is the per-round cost times
	/// roundsToLoad (how many rounds are actually missing from the magazine); otherwise it's a
	/// flat cost for a full reload and roundsToLoad is ignored.
	/// </summary>
	public static int GetReloadApCost(WeaponStats weapon, IEnumerable<string> equippedAttachments, int roundsToLoad)
	{
		int perReloadCost = weapon.ReloadApCost;
		foreach (string id in equippedAttachments)
		{
			if (weapon.AttachmentEffects.TryGetValue(id, out var effect) && effect.ReloadApCostOverride.HasValue)
			{
				perReloadCost = effect.ReloadApCostOverride.Value;
			}
		}

		return weapon.ReloadCostIsPerRound ? perReloadCost * Math.Max(0, roundsToLoad) : perReloadCost;
	}

	/// <summary>
	/// AP cost to fire/swing using the given fire mode. Starts from FirstShotApCost when isFirstShot
	/// is set and the mode actually defines one, falling back to ApCost otherwise - a mode with no
	/// FirstShotApCost has no first-shot variance at all, so it always uses ApCost regardless of
	/// isFirstShot. An attachment's FirstShotApCostOverride only ever applies while isFirstShot is
	/// set (it can introduce first-shot variance a mode didn't otherwise have, e.g. a Stock making
	/// the first burst free); its ApCostOverride applies whenever the base ApCost would otherwise be
	/// used - that includes a first shot on a mode with no distinct first-shot cost, so an override
	/// like a sawed-off barrel's cheaper shot applies no matter how the checkbox is set. Last
	/// matching attachment wins, same as GetMagazineCapacity/GetReloadApCost.
	/// </summary>
	public static int GetFireApCost(FireMode fireMode, IEnumerable<string> equippedAttachments, bool isFirstShot)
	{
		bool usingFirstShotCost = isFirstShot && fireMode.FirstShotApCost.HasValue;
		int cost = usingFirstShotCost ? fireMode.FirstShotApCost!.Value : fireMode.ApCost;

		foreach (string id in equippedAttachments)
		{
			if (!fireMode.AttachmentEffects.TryGetValue(id, out var effect))
			{
				continue;
			}

			if (isFirstShot && effect.FirstShotApCostOverride.HasValue)
			{
				cost = effect.FirstShotApCostOverride.Value;
			}
			else if (!usingFirstShotCost && effect.ApCostOverride.HasValue)
			{
				cost = effect.ApCostOverride.Value;
			}
		}

		return cost;
	}
}
