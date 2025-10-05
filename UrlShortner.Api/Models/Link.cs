namespace UrlShortener.Api.Models;

public class Link
{
    public int Id { get; set; }
    public string OriginalUrl { get; set; } = default!;
    public string Slug { get; set; } = default!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int Clicks { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
