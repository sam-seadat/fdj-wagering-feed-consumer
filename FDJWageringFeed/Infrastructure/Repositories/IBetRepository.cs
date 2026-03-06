namespace FDJWageringFeed.Infrastructure.Repositories
{
    public interface IBetRepository
    {
        Task AddBetAsync(Bet bet);

        IReadOnlyCollection<Bet> GetCustomerBets(int customerId);

        decimal GetCustomerStandToWin(int customerId);
    }
}
