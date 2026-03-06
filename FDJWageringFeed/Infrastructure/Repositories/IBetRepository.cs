namespace FDJWageringFeed.Infrastructure.Repositories
{
    public interface IBetRepository
    {
        void AddBet(Bet bet);

        IReadOnlyCollection<Bet> GetCustomerBets(int customerId);

        decimal GetCustomerStandToWin(int customerId);
    }
}
