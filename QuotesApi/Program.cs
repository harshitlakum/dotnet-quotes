using System.Threading.RateLimiting;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.OpenApi.Models;
using QuotesApi.Models;
using QuotesApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ProblemDetails for standardized errors
builder.Services.AddProblemDetails();

// Rate limiting: 5 requests / 10s per IP
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromSeconds(10),
                QueueLimit = 0
            }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// Output caching
builder.Services.AddOutputCache();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Quotes API", Version = "v1" }));

// In-memory store
builder.Services.AddSingleton<IQuoteStore, InMemoryQuoteStore>();

var app = builder.Build();

// Middleware
app.UseExceptionHandler();        // RFC7807 ProblemDetails
// app.UseHttpsRedirection();     // disabled for local simplicity
app.UseRateLimiter();
app.UseOutputCache();
app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Quotes API v1"));

// Health
app.MapGet("/healthz", () => Results.Ok(new { ok = true }));

// Quotes API
var quotes = app.MapGroup("/api/quotes");

// GET all (cache 30s)
quotes.MapGet("/", (IQuoteStore store) =>
    Results.Ok(store.All()))
    .CacheOutput(p => p.Expire(TimeSpan.FromSeconds(30)).Tag("quotes"));

// GET by id
quotes.MapGet("/{id:int}", (int id, IQuoteStore store) =>
{
    var q = store.Get(id);
    return q is null ? Results.NotFound() : Results.Ok(q);
}).CacheOutput(p => p.Expire(TimeSpan.FromSeconds(30)));

// POST create (invalidate cache tag)
quotes.MapPost("/", (QuoteCreate input, IQuoteStore store, IOutputCacheStore cache) =>
{
    var errors = Validate(input);
    if (errors.Count > 0) return Results.ValidationProblem(errors);

    var created = store.Add(input);
    cache.EvictByTagAsync("quotes", default);
    return Results.Created($"/api/quotes/{created.Id}", created);
});

// PUT update (invalidate)
quotes.MapPut("/{id:int}", (int id, QuoteCreate input, IQuoteStore store, IOutputCacheStore cache) =>
{
    var errors = Validate(input);
    if (errors.Count > 0) return Results.ValidationProblem(errors);

    var ok = store.Update(id, input);
    if (!ok) return Results.NotFound();
    cache.EvictByTagAsync("quotes", default);
    return Results.NoContent();
});

// DELETE (invalidate)
quotes.MapDelete("/{id:int}", (int id, IQuoteStore store, IOutputCacheStore cache) =>
{
    var ok = store.Delete(id);
    if (!ok) return Results.NotFound();
    cache.EvictByTagAsync("quotes", default);
    return Results.NoContent();
});

app.Run();

// Simple validation
static Dictionary<string, string[]> Validate(QuoteCreate input)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(input.Text))
        errors["Text"] = new[] { "Text is required." };
    if (string.IsNullOrWhiteSpace(input.Author))
        errors["Author"] = new[] { "Author is required." };
    if (!string.IsNullOrWhiteSpace(input.Text) && input.Text.Length > 280)
        errors["Text"] = (errors.ContainsKey("Text")
            ? errors["Text"].Concat(new[] { "Max length 280." }).ToArray()
            : new[] { "Max length 280." });
    return errors;
}
