public class Bet
{
    public int FixtureId { get; set; }

    public string OutcomeKey { get; set; }

    public int CustomerId { get; set; }

    public decimal Odds { get; set; }

    public decimal Stake { get; set; }

    public decimal StandToWin()
    {
        var payout = Stake * Odds;
        return payout - Stake;
    }
}