using DemoApi.Data;
using Microsoft.EntityFrameworkCore;
using WebApiFramework;

var builder = WebApplication.CreateBuilder(args);

var options = new FrameworkOptions();
builder.Configuration.GetSection("Framework").Bind(options);
builder.Services.AddSingleton(options);

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddFrameworkAuth(options);
builder.Services.AddFrameworkRateLimiting(options);
builder.Services.AddFrameworkSwagger(options);        // NEW

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Seed(db);
}

app.UseFrameworkSwagger();                            // NEW, first
app.UseFrameworkRateLimiting();
app.UseFrameworkAuth();
app.MapControllers();
app.Run();