using FlashTix.Api.DTOs;
using FlashTix.Domain.Entities;
using FlashTix.Domain.Enums;
using FlashTix.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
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

//GET seats in an event
app.MapGet("/events/{id:int}/seats", async (int id, AppDbContext db) =>
{
    if (!await db.Events.AnyAsync(e => e.Id == id))
    {
        return Results.NotFound();
    }

    var seats = await db.Seats
        .Where(s => s.EventId == id)
        .OrderBy(s => s.Id)
        .Select(s => new SeatResponse(s.Id, s.Label, s.Price))
        .ToListAsync();

    return Results.Ok(seats);

});

//Redis test
//app.MapGet("/redis-ping", async (IConnectionMultiplexer redis) =>
//{
//    var latency = await redis.GetDatabase().PingAsync();
//    return Results.Ok(latency);

//});


//POST for holding a seat
app.MapPost("/seats/{seatId:int}/hold", async (int seatId, HoldRequest req, AppDbContext db, IConnectionMultiplexer redis) =>
{
    if (!await db.Seats.AnyAsync(s => s.Id == seatId))
    {
        return Results.NotFound();
    }

    if (await db.Bookings.AnyAsync(b => b.SeatId == seatId && b.Status == BookingStatus.Confirmed))
    {
        return Results.Conflict("Seat is already booked");
    }

    var held = await redis.GetDatabase().StringSetAsync(
        $"hold:seat:{seatId}",
        req.UserId,
        TimeSpan.FromMinutes(5),
        When.NotExists
        );

    if (held)
        return Results.Ok();
    else
    {
        if (await redis.GetDatabase().StringGetAsync($"hold:seat:{seatId}") == req.UserId)
        {
            return Results.Ok();
        }
        else
        {
            return Results.Conflict("Seat is held by someone");
        }
    }

});



//POST for confirming of payment
app.MapPost("/seats/{seatId:int}/confirm", async (int seatId, ConfirmRequest req, AppDbContext db, IConnectionMultiplexer redis) =>
{

    async Task<IResult?> FindExistingAsync()
    {
        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.IdempotencyKey == req.IdempotencyKey);
        if (booking is null) return null;

        return booking.UserId == req.UserId && booking.SeatId == seatId
                ? Results.Ok(new { bookingId = booking.Id })
                : Results.Conflict("Booking Already Exists for this seat.");
    }

    var existing = await FindExistingAsync();
    if (existing is not null) return existing;


    var redisDb = redis.GetDatabase();
    var key = $"hold:seat:{seatId}";
    if (await redisDb.StringGetAsync(key) != req.UserId)
    {
        return Results.Conflict("You don't hold this seat");
    }

    var booking = new Booking
    {
        SeatId = seatId,
        UserId = req.UserId,
        IdempotencyKey = req.IdempotencyKey,
        Status = BookingStatus.Confirmed,
        CreatedAtUtc = DateTimeOffset.UtcNow
    };
    db.Bookings.Add(booking);

    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
    {
        return await FindExistingAsync() ?? Results.Conflict("Seat is already booked");
    }

    await redisDb.LockReleaseAsync(key, req.UserId);
    return Results.Ok(new { bookingId = booking.Id }); 

});



app.Run();
