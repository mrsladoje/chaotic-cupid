using Shared.Dtos;
using Xunit;

namespace ChaoticCupid.Tests;

/// <summary>
/// End-to-end tests: a real in-memory server + real SignalR clients, exercising every spec
/// requirement through the actual wire protocol. The cupid is triggered deterministically per
/// round (the background timer is disabled via a huge interval) so there is no timing flakiness.
/// </summary>
public class CupidE2ETests
{
    private static readonly TimeSpan ExpectLetter = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ExpectNoLetter = TimeSpan.FromSeconds(2);

    private const string NotInterested = "Nisam zainteresovan/a za upoznavanje.";

    private static PersonRegistration Reg(string user, string city, int age, string phone = "0600000000")
        => new(user, city, age, phone);

    [Fact]
    public async Task Req2_3_TwoPeople_EachReceivesLetterFromTheOther_NeverFromSelf()
    {
        using var factory = TestApp.Create();
        await using var alice = await TestClient.ConnectAsync(factory, "alice");
        await using var bob = await TestClient.ConnectAsync(factory, "bob");
        Assert.True((await alice.RegisterAsync(Reg("alice", "Novi Sad", 25))).Success);
        Assert.True((await bob.RegisterAsync(Reg("bob", "Novi Sad", 26))).Success);

        await TestApp.TriggerCupidAsync(factory);

        var toAlice = await alice.WaitForLetterAsync(ExpectLetter);
        var toBob = await bob.WaitForLetterAsync(ExpectLetter);

        Assert.NotNull(toAlice);
        Assert.NotNull(toBob);
        Assert.Equal("bob", toAlice!.From.Username);   // never from self
        Assert.Equal("alice", toBob!.From.Username);
    }

    [Fact]
    public async Task Req2_SinglePerson_ReceivesNothing()
    {
        using var factory = TestApp.Create();
        await using var solo = await TestClient.ConnectAsync(factory, "solo");
        Assert.True((await solo.RegisterAsync(Reg("solo", "Niš", 30))).Success);

        await TestApp.TriggerCupidAsync(factory);

        Assert.Null(await solo.WaitForLetterAsync(ExpectNoLetter));
    }

    [Fact]
    public async Task Req5_NoNewLetterUntilPreviousIsConfirmed()
    {
        using var factory = TestApp.Create();
        await using var alice = await TestClient.ConnectAsync(factory, "alice");
        await using var bob = await TestClient.ConnectAsync(factory, "bob");
        await alice.RegisterAsync(Reg("alice", "Novi Sad", 25));
        await bob.RegisterAsync(Reg("bob", "Novi Sad", 25));

        await TestApp.TriggerCupidAsync(factory);
        Assert.NotNull(await alice.WaitForLetterAsync(ExpectLetter)); // first letter

        // Second round without confirming -> alice is locked -> nothing new.
        await TestApp.TriggerCupidAsync(factory);
        Assert.Null(await alice.WaitForLetterAsync(ExpectNoLetter));

        // After confirming, the lock clears and alice receives again.
        await alice.ConfirmAsync();
        await TestApp.TriggerCupidAsync(factory);
        Assert.NotNull(await alice.WaitForLetterAsync(ExpectLetter));
    }

    [Fact]
    public async Task Req6_BlockedUser_NeverAppearsAsSender()
    {
        using var factory = TestApp.Create();
        await using var alice = await TestClient.ConnectAsync(factory, "alice");
        await using var bob = await TestClient.ConnectAsync(factory, "bob");
        await using var carol = await TestClient.ConnectAsync(factory, "carol");
        await alice.RegisterAsync(Reg("alice", "Novi Sad", 25));
        await bob.RegisterAsync(Reg("bob", "Novi Sad", 25));
        await carol.RegisterAsync(Reg("carol", "Novi Sad", 25));

        await alice.BlockAsync("bob"); // alice must never receive a letter "from" bob again

        // With bob excluded, alice's only candidate is carol — over many rounds it's always carol.
        for (var round = 0; round < 5; round++)
        {
            await TestApp.TriggerCupidAsync(factory);

            var toAlice = await alice.WaitForLetterAsync(ExpectLetter);
            Assert.NotNull(toAlice);
            Assert.NotEqual("bob", toAlice!.From.Username);
            Assert.Equal("carol", toAlice.From.Username);

            await alice.ConfirmAsync();
            await bob.ConfirmAsync();
            await carol.ConfirmAsync();
        }
    }

    [Fact]
    public async Task Req4_PhoneShownExceptForNotInterestedTagline()
    {
        using var factory = TestApp.Create();
        await using var alice = await TestClient.ConnectAsync(factory, "alice");
        await using var bob = await TestClient.ConnectAsync(factory, "bob");
        await alice.RegisterAsync(Reg("alice", "Novi Sad", 25, "0611111111"));
        await bob.RegisterAsync(Reg("bob", "Novi Sad", 25, "0622222222"));

        var sawNotInterested = false;
        var sawOtherTagline = false;

        // 50 rounds makes it overwhelmingly likely (~1 - (2/3)^50) that both branches are exercised,
        // while the phone invariant below is asserted on every single letter regardless.
        for (var round = 0; round < 50; round++)
        {
            await TestApp.TriggerCupidAsync(factory);

            var letter = await alice.WaitForLetterAsync(ExpectLetter);
            Assert.NotNull(letter);

            if (letter!.Message == NotInterested)
            {
                Assert.Null(letter.From.Phone);                       // req. 4: phone hidden
                sawNotInterested = true;
            }
            else
            {
                Assert.False(string.IsNullOrEmpty(letter.From.Phone)); // phone present otherwise
                Assert.Equal("0622222222", letter.From.Phone);        // bob's real number
                sawOtherTagline = true;
            }

            await alice.ConfirmAsync();
            await bob.ConfirmAsync();
        }

        Assert.True(sawNotInterested, "Expected at least one 'not interested' letter across 50 rounds.");
        Assert.True(sawOtherTagline, "Expected at least one other tagline across 50 rounds.");
    }

    [Theory]
    [InlineData("", "Novi Sad", 25, "0601234567", false)]    // empty username
    [InlineData("ana", "", 25, "0601234567", false)]          // empty city
    [InlineData("ana", "Novi Sad", -1, "0601234567", false)]  // negative age
    [InlineData("ana", "Novi Sad", 25, "06ab", false)]        // non-digit phone
    [InlineData("ana", "Novi Sad", 25, "0601234567", true)]   // valid
    public async Task Req1_RegistrationValidatesInput(string user, string city, int age, string phone, bool expectedSuccess)
    {
        using var factory = TestApp.Create();
        await using var client = await TestClient.ConnectAsync(factory, user);

        var result = await client.RegisterAsync(new PersonRegistration(user, city, age, phone));

        Assert.Equal(expectedSuccess, result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.Message)); // always an explanatory message
    }
}
