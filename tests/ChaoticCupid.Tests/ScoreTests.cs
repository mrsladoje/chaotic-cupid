using Server.Services;
using Server.State;
using Xunit;

namespace ChaoticCupid.Tests;

/// <summary>Fast unit tests for the deterministic scoring rules (req. 3) and the crypto RNG.</summary>
public class ScoreTests
{
    private static PersonSnapshot Person(string city, int age) =>
        new("u", city, age, "060", ConnectionId: null, AwaitingConfirmation: false,
            Blocked: new HashSet<string>());

    [Fact]
    public void SameCity_AndAgeWithinTwo_Gives50()
        => Assert.Equal(50, CupidService.BaseScore(Person("Novi Sad", 25), Person("Novi Sad", 27)));

    [Fact]
    public void SameCity_FarAge_Gives30()
        => Assert.Equal(30, CupidService.BaseScore(Person("Novi Sad", 25), Person("Novi Sad", 40)));

    [Fact]
    public void DifferentCity_AgeWithinTwo_Gives20()
        => Assert.Equal(20, CupidService.BaseScore(Person("Niš", 25), Person("Beograd", 26)));

    [Fact]
    public void DifferentCity_FarAge_Gives0()
        => Assert.Equal(0, CupidService.BaseScore(Person("Niš", 20), Person("Beograd", 40)));

    [Fact]
    public void AgeDifferenceOfExactlyTwo_CountsAsClose()
        => Assert.Equal(50, CupidService.BaseScore(Person("Novi Sad", 25), Person("Novi Sad", 23)));

    [Fact]
    public void AgeDifferenceOfThree_DoesNotCount()
        => Assert.Equal(30, CupidService.BaseScore(Person("Novi Sad", 25), Person("Novi Sad", 28)));

    [Fact]
    public void CityComparisonIsCaseInsensitive()
        => Assert.Equal(30, CupidService.BaseScore(Person("novi sad", 25), Person("NOVI SAD", 40)));

    [Fact]
    public void CryptoRandom_StaysWithinInclusiveRange()
    {
        for (var i = 0; i < 2000; i++)
            Assert.InRange(CryptoRandom.Next(0, 100), 0, 100);
    }
}
