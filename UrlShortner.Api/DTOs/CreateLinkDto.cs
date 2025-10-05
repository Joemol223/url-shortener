namespace UrlShortener.Api.DTOs;

public record CreateLinkDto(string OriginalUrl, string? Slug, DateTime? ExpiresAt);

