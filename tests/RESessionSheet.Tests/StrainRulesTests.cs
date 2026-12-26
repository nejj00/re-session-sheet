using RESessionSheet.Domain.Model;
using RESessionSheet.Domain.Rules;

namespace RESessionSheet.Tests;

public class StrainRulesTests
{
	[Fact]
	public void SetStrain_BelowMax_JustSetsValue()
	{
		var health = new HealthTrack { CurrentHp = 14 };
		var strain = new Strain { Value = 3 };

		var target = StrainRules.SetStrain(health, strain, 9);

		Assert.Equal(StrainDamageTarget.None, target);
		Assert.Equal(9, strain.Value);
		Assert.Equal(14, health.CurrentHp);
	}

	[Fact]
	public void SetStrain_ReachingMaxWithNoArmor_DealsOneDamageToHealthAndResets()
	{
		var health = new HealthTrack { CurrentHp = 14 };
		var strain = new Strain { Value = 9 };

		var target = StrainRules.SetStrain(health, strain, StrainRules.Max);

		Assert.Equal(StrainDamageTarget.Health, target);
		Assert.Equal(0, strain.Value);
		Assert.Equal(13, health.CurrentHp);
	}

	[Fact]
	public void SetStrain_ReachingMaxWithArmorUp_DamagesArmorNotHealth()
	{
		var health = new HealthTrack { CurrentHp = 14 };
		health.Armor.Type = ArmorType.Medium;
		health.Armor.CurrentHp = 2;
		var strain = new Strain { Value = 9 };

		var target = StrainRules.SetStrain(health, strain, StrainRules.Max);

		Assert.Equal(StrainDamageTarget.Armor, target);
		Assert.Equal(0, strain.Value);
		Assert.Equal(1, health.Armor.CurrentHp);
		Assert.Equal(14, health.CurrentHp);
	}

	[Fact]
	public void SetStrain_ReachingMaxWithArmorDepleted_FallsThroughToHealth()
	{
		var health = new HealthTrack { CurrentHp = 14 };
		health.Armor.Type = ArmorType.Medium;
		health.Armor.CurrentHp = 0;
		var strain = new Strain { Value = 9 };

		var target = StrainRules.SetStrain(health, strain, StrainRules.Max);

		Assert.Equal(StrainDamageTarget.Health, target);
		Assert.Equal(0, strain.Value);
		Assert.Equal(0, health.Armor.CurrentHp);
		Assert.Equal(13, health.CurrentHp);
	}

	[Fact]
	public void SetStrain_AtZeroHpWithNoArmor_NeverGoesNegative()
	{
		var health = new HealthTrack { CurrentHp = 0 };
		var strain = new Strain { Value = 9 };

		var target = StrainRules.SetStrain(health, strain, StrainRules.Max);

		Assert.Equal(StrainDamageTarget.Health, target);
		Assert.Equal(0, strain.Value);
		Assert.Equal(0, health.CurrentHp);
	}

	[Fact]
	public void SetStrain_NegativeValue_ClampsToZero()
	{
		var health = new HealthTrack { CurrentHp = 14 };
		var strain = new Strain { Value = 3 };

		var target = StrainRules.SetStrain(health, strain, -5);

		Assert.Equal(StrainDamageTarget.None, target);
		Assert.Equal(0, strain.Value);
		Assert.Equal(14, health.CurrentHp);
	}
}
