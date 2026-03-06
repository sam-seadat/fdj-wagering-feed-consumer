using System.Text.Json.Serialization;

namespace FDJWageringFeed.DTOs;

public record CustomerDto
{
    public int Id { get; set; }

    public string CustomerName { get; set; }
}