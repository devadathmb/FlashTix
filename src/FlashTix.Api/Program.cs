using FlashTix.Api.Endpoints;
using FlashTix.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

//Scoped connection to Postgres
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"));
});

//Singleton Connection to Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!)
    );

var app = builder.Build();

//Seeding in Development (Event 1 with 100 seats)
if (builder.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(db);
}

app.MapEventEndpoints();

app.MapSeatEndpoints();

//Redis test
//app.MapGet("/redis-ping", async (IConnectionMultiplexer redis) =>
//{
//    var latency = await redis.GetDatabase().PingAsync();
//    return Results.Ok(latency);

//});






app.Run();
