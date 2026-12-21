using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register the LotService
builder.Services.AddScoped<LotService>();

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
    app.MapScalarApiReference();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
