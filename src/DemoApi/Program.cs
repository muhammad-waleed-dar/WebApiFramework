using DemoApi.Data;
using Microsoft.EntityFrameworkCore;
using WebApiFramework.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.AddFramework();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Seed(db);
}

app.UseFramework();
app.MapControllers();
app.Run();
