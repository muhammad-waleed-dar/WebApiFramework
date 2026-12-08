using DemoApi.Data;
using Microsoft.EntityFrameworkCore;
using WebApiFramework;

var builder = WebApplication.CreateBuilder(args);

// Read the "Framework" section ourselves until Waleed's AddFramework exists
var options = new FrameworkOptions();
builder.Configuration.GetSection("Framework").Bind(options);
builder.Services.AddSingleton(options);

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

// Create the database and add seed data on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Seed(db);
}

app.MapControllers();
app.Run();