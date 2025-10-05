using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.DTOs;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- CORS (TEMP: wide-open to prove it works) ----
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("web", p => p
        .AllowAnyOrigin()    // <— TEMP: prove CORS is the issue
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// ---- EF Core ----
builder.Services.AddDbContext<AppDb>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Swagger (keep on in dev)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseHttpsRedirection();

// IMPORTANT: CORS BEFORE endpoints
app.UseCors("web");

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ---------- Endpoints ----------

// Create a short link
app.MapPost("/api/links", async (CreateLinkDto dto, AppDb db) =>
{
    if (string.IsNullOrWhiteSpace(dto.OriginalUrl) ||
        !(Uri.TryCreate(dto.OriginalUrl, UriKind.Absolute, out var u) &&
          (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)))
    {
        return Results.BadRequest(new { message = "Please provide a valid http(s) URL." });
    }

    string slug = string.IsNullOrWhiteSpace(dto.Slug) ? SlugGenerator.New() : dto.Slug!.Trim();
    if (await db.Links.AnyAsync(l => l.Slug == slug))
        return Results.Conflict(new { message = "Slug is already taken. Try another." });

    var link = new Link
    {
        OriginalUrl = dto.OriginalUrl,
        Slug = slug,
        ExpiresAt = dto.ExpiresAt
    };

    db.Links.Add(link);
    await db.SaveChangesAsync();
    return Results.Ok(link);
});

// Redirect by slug
app.MapGet("/s/{slug}", async (string slug, AppDb db, HttpResponse res) =>
{
    var link = await db.Links.SingleOrDefaultAsync(l => l.Slug == slug);
    if (link is null) return Results.NotFound();
    if (link.ExpiresAt is not null && link.ExpiresAt <= DateTime.UtcNow) return Results.NotFound();

    link.Clicks++;
    await db.SaveChangesAsync();
    res.Redirect(link.OriginalUrl, false);
    return Results.Empty;
});

// List links
app.MapGet("/api/links", async (AppDb db, int page = 1, int pageSize = 20) =>
{
    page = Math.Max(1, page);
    pageSize = Math.Clamp(pageSize, 1, 100);

    var total = await db.Links.CountAsync();
    var items = await db.Links
        .OrderByDescending(l => l.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return Results.Ok(new { total, page, pageSize, items });
});

// Delete link
app.MapDelete("/api/links/{id:int}", async (int id, AppDb db) =>
{
    var link = await db.Links.FindAsync(id);
    if (link is null) return Results.NotFound();
    db.Remove(link);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
