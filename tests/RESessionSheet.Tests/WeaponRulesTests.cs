using RESessionSheet.Domain.Model;
using RESessionSheet.Domain.Rules;

namespace RESessionSheet.Tests;

public class WeaponRulesTests
{
	private static WeaponStats BuildFlatReloadWeapon() => new()
	{
		AmmoType = AmmoType.Pistol,
		MagazineCapacity = 16,
		ReloadApCost = 1,
		ReloadCostIsPerRound = false,
		AttachmentEffects = new Dictionary<string, WeaponAttachmentEffect>
		{
			["extended-magazine"] = new WeaponAttachmentEffect { MagazineCapacityOverride = 21, ReloadApCostOverride = 2 },
		},
	};

	private static WeaponStats BuildPerRoundReloadWeapon() => new()
	{
		AmmoType = AmmoType.Shotgun,
		MagazineCapacity = 7,
		ReloadApCost = 2,
		ReloadCostIsPerRound = true,
		AttachmentEffects = new Dictionary<string, WeaponAttachmentEffect>
		{
			["side-saddle"] = new WeaponAttachmentEffect { ReloadApCostOverride = 1 },
		},
	};

	[Fact]
	public void GetMagazineCapacity_NoAttachments_ReturnsBaseCapacity()
	{
		var weapon = BuildFlatReloadWeapon();

		Assert.Equal(16, WeaponRules.GetMagazineCapacity(weapon, Array.Empty<string>()));
	}

	[Fact]
	public void GetMagazineCapacity_WithExtendedMagazine_ReturnsOverride()
	{
		var weapon = BuildFlatReloadWeapon();

		Assert.Equal(21, WeaponRules.GetMagazineCapacity(weapon, new[] { "extended-magazine" }));
	}

	[Fact]
	public void GetMagazineCapacity_UnknownAttachment_IsIgnored()
	{
		var weapon = BuildFlatReloadWeapon();

		Assert.Equal(16, WeaponRules.GetMagazineCapacity(weapon, new[] { "laser-sight" }));
	}

	[Fact]
	public void GetReloadApCost_FlatWeapon_IgnoresRoundsToLoad()
	{
		var weapon = BuildFlatReloadWeapon();

		Assert.Equal(1, WeaponRules.GetReloadApCost(weapon, Array.Empty<string>(), roundsToLoad: 10));
	}

	[Fact]
	public void GetReloadApCost_FlatWeapon_WithExtendedMagazine_UsesOverride()
	{
		var weapon = BuildFlatReloadWeapon();

		Assert.Equal(2, WeaponRules.GetReloadApCost(weapon, new[] { "extended-magazine" }, roundsToLoad: 5));
	}

	[Fact]
	public void GetReloadApCost_PerRoundWeapon_ScalesWithRoundsToLoad()
	{
		var weapon = BuildPerRoundReloadWeapon();

		Assert.Equal(6, WeaponRules.GetReloadApCost(weapon, Array.Empty<string>(), roundsToLoad: 3));
	}

	[Fact]
	public void GetReloadApCost_PerRoundWeapon_WithSideSaddle_UsesCheaperPerRoundCost()
	{
		var weapon = BuildPerRoundReloadWeapon();

		Assert.Equal(3, WeaponRules.GetReloadApCost(weapon, new[] { "side-saddle" }, roundsToLoad: 3));
	}

	[Fact]
	public void GetReloadApCost_NegativeRoundsToLoad_ClampsToZero()
	{
		var weapon = BuildPerRoundReloadWeapon();

		Assert.Equal(0, WeaponRules.GetReloadApCost(weapon, Array.Empty<string>(), roundsToLoad: -3));
	}

	[Fact]
	public void GetFireApCost_NoFirstShotVariance_SameCostEitherWay()
	{
		var fireMode = new FireMode { ApCost = 3 };

		Assert.Equal(3, WeaponRules.GetFireApCost(fireMode, Array.Empty<string>(), isFirstShot: true));
		Assert.Equal(3, WeaponRules.GetFireApCost(fireMode, Array.Empty<string>(), isFirstShot: false));
	}

	[Fact]
	public void GetFireApCost_WithFirstShotVariance_UsesFirstShotCostWhenChecked()
	{
		var fireMode = new FireMode { ApCost = 4, FirstShotApCost = 3 };

		Assert.Equal(3, WeaponRules.GetFireApCost(fireMode, Array.Empty<string>(), isFirstShot: true));
		Assert.Equal(4, WeaponRules.GetFireApCost(fireMode, Array.Empty<string>(), isFirstShot: false));
	}

	[Fact]
	public void GetFireApCost_AttachmentOverridesFollowUpCost_RegardlessOfFirstShotVariance()
	{
		var fireMode = new FireMode
		{
			ApCost = 4,
			FirstShotApCost = 3,
			AttachmentEffects = new Dictionary<string, FireModeAttachmentEffect>
			{
				["stock"] = new FireModeAttachmentEffect { ApCostOverride = 2 },
			},
		};

		Assert.Equal(2, WeaponRules.GetFireApCost(fireMode, new[] { "stock" }, isFirstShot: false));
		Assert.Equal(3, WeaponRules.GetFireApCost(fireMode, new[] { "stock" }, isFirstShot: true));
	}

	[Fact]
	public void GetFireApCost_AttachmentOverrideAppliesRegardlessOfCheckbox_WhenModeHasNoFirstShotVariance()
	{
		var fireMode = new FireMode
		{
			ApCost = 4,
			AttachmentEffects = new Dictionary<string, FireModeAttachmentEffect>
			{
				["sawed-off-barrel"] = new FireModeAttachmentEffect { ApCostOverride = 2 },
			},
		};

		Assert.Equal(2, WeaponRules.GetFireApCost(fireMode, new[] { "sawed-off-barrel" }, isFirstShot: true));
		Assert.Equal(2, WeaponRules.GetFireApCost(fireMode, new[] { "sawed-off-barrel" }, isFirstShot: false));
	}

	[Fact]
	public void GetFireApCost_AttachmentIntroducesFirstShotDiscount_NotPresentOnBaseFireMode()
	{
		var fireMode = new FireMode
		{
			ApCost = 3,
			AttachmentEffects = new Dictionary<string, FireModeAttachmentEffect>
			{
				["stock"] = new FireModeAttachmentEffect { FirstShotApCostOverride = 0 },
			},
		};

		Assert.Equal(0, WeaponRules.GetFireApCost(fireMode, new[] { "stock" }, isFirstShot: true));
		Assert.Equal(3, WeaponRules.GetFireApCost(fireMode, new[] { "stock" }, isFirstShot: false));
		Assert.Equal(3, WeaponRules.GetFireApCost(fireMode, Array.Empty<string>(), isFirstShot: true));
	}

	[Fact]
	public void GetFireApCost_UnknownAttachment_IsIgnored()
	{
		var fireMode = new FireMode { ApCost = 3, FirstShotApCost = 1 };

		Assert.Equal(1, WeaponRules.GetFireApCost(fireMode, new[] { "laser-sight" }, isFirstShot: true));
	}
}
