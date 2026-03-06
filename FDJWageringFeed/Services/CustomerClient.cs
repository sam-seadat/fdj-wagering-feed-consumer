using FDJWageringFeed.DTOs;
using FDJWageringFeed.Options;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System.Net;

namespace FDJWageringFeed.Services;

public class CustomerClient
{
    private readonly HttpClient _http;
    private readonly WageringFeedOptions _options;
    private readonly ILogger<CustomerClient> _logger;

    public CustomerClient(HttpClient http,
                          IOptions<WageringFeedOptions> options,
                          ILogger<CustomerClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CustomerDto?> GetCustomer(int customerId, CancellationToken cancellationToken)
    {
        var requestUrl = $"{_options.CustomerApiUrl}?customerId={customerId}&candidateId={_options.CandidateId}";

        _logger.LogDebug("Calling Customer API for {CustomerId}", customerId);

        try
        {
            using var response = await _http.GetAsync(requestUrl, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Customer API returned 404 for {CustomerId}", customerId);

                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Customer API returned unexpected status {StatusCode} for {CustomerId}", response.StatusCode, customerId);

                throw new InvalidOperationException($"Customer API returned {response.StatusCode}");
            }

            var customer = await response.Content.ReadFromJsonAsync<CustomerDto>();

            if (customer == null)
            {
                _logger.LogError("Customer API returned null payload for {CustomerId}", customerId);

                throw new InvalidOperationException("Customer API returned empty response");
            }

            _logger.LogDebug("Customer {CustomerId} retrieved successfully", customerId);

            return customer;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Customer API for {CustomerId}", customerId);

            throw;
        }
    }
}