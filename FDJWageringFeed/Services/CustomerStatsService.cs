using FDJWageringFeed.DTOs;
using FDJWageringFeed.Infrastructure.Repositories;
using Microsoft.Extensions.Logging;

namespace FDJWageringFeed.Services;

public class CustomerStatsService
{
    private readonly IBetRepository _repo;
    private readonly CustomerClient _client;
    private readonly ILogger<CustomerStatsService> _logger;

    public CustomerStatsService(IBetRepository repo,
                                CustomerClient client,
                                ILogger<CustomerStatsService> logger)
    {
        _repo = repo;
        _client = client;
        _logger = logger;
    }

    public async Task<CustomerStatsDto> GetStatsAsync(
            int customerId, 
            //string candidateId,
            CancellationToken cancellationToken)
    {
        _logger.LogDebug("Calculating stand-to-win total for customer {CustomerId}",customerId);

        var total = _repo.GetCustomerStandToWin(customerId);

        _logger.LogDebug("Fetching customer details for {CustomerId}",customerId);

        var customer = await _client.GetCustomer(customerId, cancellationToken);

        if (customer == null)
        {
            _logger.LogWarning("Customer {CustomerId} not found in customer API",customerId);

            throw new KeyNotFoundException($"Customer {customerId} has not appeared in the wagering feed yet.");
        }

        _logger.LogDebug("Returning stats for customer {CustomerId} with stand-to-win {StandToWin}",customerId,total);

        return new CustomerStatsDto
        {
            CustomerId = customerId,
            Name = customer.CustomerName,
            TotalStandToWin = total,
        };
    }
}