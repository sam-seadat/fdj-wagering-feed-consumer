namespace FDJWageringFeed.DTOs
{
    public record CustomerStatsDto
    {
        public int CustomerId { get; init; }

        public string Name { get; init; } = string.Empty;

        public decimal TotalStandToWin { get; init; }
    }
}
