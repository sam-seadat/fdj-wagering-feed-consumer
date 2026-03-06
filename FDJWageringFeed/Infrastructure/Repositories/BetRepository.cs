using System.Collections.Concurrent;
using FDJWageringFeed.Domain;

namespace FDJWageringFeed.Infrastructure.Repositories;

public class BetRepository : IBetRepository
{
    private readonly ConcurrentDictionary<int, ConcurrentBag<Bet>> _bets = new();
    private readonly ConcurrentDictionary<int, decimal> _customerTotals = new();

    public Task AddBetAsync(Bet bet)
    {
        var bag = _bets.GetOrAdd(bet.CustomerId, _ => new ConcurrentBag<Bet>());
        bag.Add(bet);

        var standToWin = bet.StandToWin();

        _customerTotals.AddOrUpdate(
            bet.CustomerId,
            standToWin,
            (_, current) => current + standToWin
        );

        return Task.CompletedTask;
    }

    public IReadOnlyCollection<Bet> GetCustomerBets(int customerId)
    {
        return _bets.TryGetValue(customerId, out var bets) ? bets : Array.Empty<Bet>();
    }

    public decimal GetCustomerStandToWin(int customerId)
    {
        return _customerTotals.TryGetValue(customerId, out var total)
            ? total
            : 0m;
    }
}