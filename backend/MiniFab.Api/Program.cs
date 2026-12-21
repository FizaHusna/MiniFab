using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Connect EF Core to PostgreSQL
builder.Services.AddDbContext<FabDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FabDb")));

var app = builder.Build();

// On startup: create/update tables, then add starting data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FabDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.SeedAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
