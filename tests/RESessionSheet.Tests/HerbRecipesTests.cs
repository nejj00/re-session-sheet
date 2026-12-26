using RESessionSheet.Domain.Rules;

namespace RESessionSheet.Tests;

public class HerbRecipesTests
{
	[Fact]
	public void Green_Heals1Hp()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green });
		Assert.NotNull(effect);
		Assert.Equal(1, effect!.HpHealed);
		Assert.Equal(0, effect.StrainHealed);
		Assert.Equal(0, effect.SoakAmount);
		Assert.False(effect.GrantsPoisonImmunity);
	}

	[Fact]
	public void GreenGreen_Heals3Hp()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Green });
		Assert.NotNull(effect);
		Assert.Equal(3, effect!.HpHealed);
	}

	[Fact]
	public void GreenGreenGreen_Heals6Hp()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Green, HerbColor.Green });
		Assert.NotNull(effect);
		Assert.Equal(6, effect!.HpHealed);
	}

	[Fact]
	public void GreenRed_Heals4Hp_AndGrantsSoakPlus1()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Red });
		Assert.NotNull(effect);
		Assert.Equal(4, effect!.HpHealed);
		Assert.Equal(1, effect.SoakAmount);
		Assert.False(effect.GrantsPoisonImmunity);
	}

	[Fact]
	public void GreenGreenRed_Heals6Hp_AndGrantsSoakPlus2()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Green, HerbColor.Red });
		Assert.NotNull(effect);
		Assert.Equal(6, effect!.HpHealed);
		Assert.Equal(2, effect.SoakAmount);
		Assert.False(effect.GrantsPoisonImmunity);
	}

	[Fact]
	public void GreenBlue_Heals2Hp_AndGrantsPoisonImmunity()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Blue });
		Assert.NotNull(effect);
		Assert.Equal(2, effect!.HpHealed);
		Assert.True(effect.GrantsPoisonImmunity);
		Assert.Equal(0, effect.SoakAmount);
	}

	[Fact]
	public void GreenGreenBlue_Heals4Hp_AndGrantsPoisonImmunity()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Green, HerbColor.Blue });
		Assert.NotNull(effect);
		Assert.Equal(4, effect!.HpHealed);
		Assert.True(effect.GrantsPoisonImmunity);
	}

	[Fact]
	public void RedBlue_Heals4Strain_AndGrantsPoisonImmunity_NoHp()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Red, HerbColor.Blue });
		Assert.NotNull(effect);
		Assert.Equal(0, effect!.HpHealed);
		Assert.Equal(4, effect.StrainHealed);
		Assert.True(effect.GrantsPoisonImmunity);
	}

	[Fact]
	public void RedGreenBlue_Heals5HpAnd5Strain_GrantsSoakPlus1AndPoisonImmunity()
	{
		var effect = HerbRecipes.Resolve(new[] { HerbColor.Red, HerbColor.Green, HerbColor.Blue });
		Assert.NotNull(effect);
		Assert.Equal(5, effect!.HpHealed);
		Assert.Equal(5, effect.StrainHealed);
		Assert.Equal(1, effect.SoakAmount);
		Assert.True(effect.GrantsPoisonImmunity);
	}

	[Fact]
	public void ComboOrderDoesNotMatter()
	{
		var a = HerbRecipes.Resolve(new[] { HerbColor.Blue, HerbColor.Green, HerbColor.Red });
		var b = HerbRecipes.Resolve(new[] { HerbColor.Red, HerbColor.Green, HerbColor.Blue });
		var c = HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Red, HerbColor.Blue });

		Assert.Equal(a, b);
		Assert.Equal(b, c);
	}

	[Fact]
	public void UnknownCombo_ReturnsNull()
	{
		Assert.Null(HerbRecipes.Resolve(new[] { HerbColor.Red, HerbColor.Red }));
		Assert.Null(HerbRecipes.Resolve(new[] { HerbColor.Blue }));
		Assert.Null(HerbRecipes.Resolve(new[] { HerbColor.Green, HerbColor.Green, HerbColor.Green, HerbColor.Green }));
	}

	[Fact]
	public void EmptyCombo_ReturnsNull()
	{
		Assert.Null(HerbRecipes.Resolve(Array.Empty<HerbColor>()));
	}

	[Fact]
	public void FirstAidSpray_IsFullReset()
	{
		Assert.True(HerbRecipes.FirstAidSpray.FullReset);
		Assert.Equal(0, HerbRecipes.FirstAidSpray.HpHealed);
	}
}
