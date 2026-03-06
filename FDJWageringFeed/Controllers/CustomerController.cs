using FDJWageringFeed.Feed;
using FDJWageringFeed.Options;
using FDJWageringFeed.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FDJWageringFeed.Controllers;

[ApiController]
[Route("customer")]
public class CustomerController : ControllerBase
{
    private readonly CustomerStatsService _service;
    private readonly WageringFeedOptions _options;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(CustomerStatsService service,
                              IOptions<WageringFeedOptions> options,
                              ILogger<CustomerController> logger)
    {
        _service = service;
        _options = options.Value;
        _logger = logger;
    }

    [HttpGet("{customerId}/stats")]
    public async Task<IActionResult> Get(int customerId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Customer stats requested for {CustomerId}", customerId);

        try
        {
            var stats = await _service.GetStatsAsync(customerId, cancellationToken);

            _logger.LogInformation("Customer stats returned for {CustomerId}",customerId);
            
            return Ok(stats);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Customer {CustomerId} not found", customerId);

            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving stats for customer {CustomerId}", customerId);
            
            return StatusCode(500, "Internal server error");
        }

    }
}