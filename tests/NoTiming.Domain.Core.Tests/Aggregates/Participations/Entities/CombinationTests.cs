using NoTiming.Domain.Aggregates;
using NoTiming.Domain.Core.Aggregates.Participations.Entities;

namespace NoTiming.Domain.Core.Tests.Aggregates.Participations.Entities;

public sealed class CombinationTests
{
    [Theory]
    [InlineData("12")]
    [InlineData("#12")]
    [InlineData("1")]
    [InlineData(" 12 ")]
    public void HasNumberOrName_WhenNumberStartsWithTheTerm_ShouldBeTrue(string term)
    {
        Assert.True(Create().HasNumberOrName(term));
    }

    [Theory]
    [InlineData("иван")]
    [InlineData("ivan")]
    [InlineData("Буря")]
    [InlineData("storm")]
    public void HasNumberOrName_WhenAthleteOrHorseNameContainsTheTerm_ShouldBeTrue(string term)
    {
        Assert.True(Create().HasNumberOrName(term));
    }

    [Theory]
    [InlineData("2")]
    [InlineData("40")]
    [InlineData("km")]
    [InlineData("Bulgaria")]
    public void HasNumberOrName_WhenTermIsAnotherNumberOrDetail_ShouldBeFalse(string term)
    {
        Assert.False(Create().HasNumberOrName(term));
    }

    static Combination Create()
    {
        var country = new Country(1, "Bulgaria", "BG", "BUL", "bg-BG");
        var athlete = new Athlete("Иван Петров", "Ivan Petrov", country, null, null, 1);
        var horse = new Horse("Буря", "Storm", null, 1);
        return new Combination(12, athlete, horse, null, "40", null, 1);
    }
}
