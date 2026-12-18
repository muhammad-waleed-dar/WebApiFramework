using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlainApi;
using PlainApi.Data;

var builder = WebApplication.CreateBuilder(args);
var apiKey = builder.Configuration["ApiKey"] ?? "demo-key-123";

builder.Services.AddControllers(o => o.Filters.Add<WrapFilter>())
    .ConfigureApiBehaviorOptions(o =>
    {
        o.SuppressMapClientErrors = true;
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var fields = ctx.ModelState
                .Where(e => e.Value!.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(x => new FieldErr(
                    string.IsNullOrEmpty(e.Key) ? "body" : char.ToLowerInvariant(e.Key[0]) + e.Key[1..], x.ErrorMessage)))
                .ToList();
            var id = ctx.HttpContext.Items["CorrelationId"]?.ToString() ?? "";
            return new ObjectResult(new ApiErr(false, new ErrBody("Validation failed", fields), id)) { StatusCode = 400 };
        };
    });

builder.Services.AddRateLimiter(o =>
{
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ctx.Request.Headers["X-Api-Key"].ToString(), _ =>
            new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("RateLimit:PermitLimit", 10), Window = TimeSpan.FromSeconds(60) }));
    o.OnRejected = async (c, _) =>
    {
        c.HttpContext.Response.Headers["Retry-After"] = "60";
        await Errors.Write(c.HttpContext, 429, "Too many requests. Please try again later.");
    };
});

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Seed(db);
}

app.UsePlainPipeline(apiKey);
app.MapControllers();
app.Run();
