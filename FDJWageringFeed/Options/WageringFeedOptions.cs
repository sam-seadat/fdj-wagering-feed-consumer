namespace FDJWageringFeed.Options;

public class WageringFeedOptions
{
    public string CandidateId { get; set; }

    public string WebSocketUrl { get; set; }

    public string CustomerApiUrl { get; set; }

    public int MaxMessageSize { get; set; }
}