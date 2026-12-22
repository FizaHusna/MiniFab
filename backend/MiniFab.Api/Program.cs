using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using MiniFab.Api.Data;
using MiniFab.Api.Services;
using MiniFab.Api.Simulation;
using Scalar.AspNetCore;
using MiniFab.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Show enums as text in JSON ("Queued" instead of 0)
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Connect EF Core to PostgreSQL
builder.Services.AddDbContext<FabDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FabDb")));

// Business rules
builder.Services.AddScoped<LotService>();

// Background fab simulator
builder.Services.AddHostedService<FabSimulator>();

// Real-time updates
builder.Services.AddSignalR();

// Allow the Angular app (port 4200) to call this API
builder.Services.AddCors(o => o.AddPolicy("web", p => p
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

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
    app.MapScalarApiReference();   // testing page at /scalar
}

app.UseCors("web");
app.UseAuthorization();
app.MapControllers();

app.MapHub<FabHub>("/hubs/fab");

app.Run();