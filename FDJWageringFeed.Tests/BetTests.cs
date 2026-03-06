using Xunit;
using FluentAssertions;

namespace FDJWageringFeed.Tests;

public class BetTests
{
    [Fact]
    public void StandToWin_Should_Be_Calculated_Correctly()
    {
        var bet = new Bet
        {
            Stake = 10m,
            Odds = 5.2m
        };

        var result = bet.StandToWin();

        result.Should().Be(42m);
    }
}