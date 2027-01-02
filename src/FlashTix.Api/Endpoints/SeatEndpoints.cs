using FlashTix.Api.DTOs;
using FlashTix.Infrastructure.Data;
using StackExchange.Redis;
using Microsoft.EntityFrameworkCore;
using FlashTix.Domain.Enums;
using FlashTix.Domain.Entities;
using Npgsql;

namespace FlashTix.Api.Endpoints
{
    public static class SeatEndpoints
    {
        public static void MapSeatEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/seats");
            
            //POST for holding a seat
            group.MapPost("/{seatId:int}/hold", async (int seatId, HoldRequest req, AppDbContext db, IConnectionMultiplexer redis) =>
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
                    TimeSpan.FromMinutes(6),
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
            group.MapPost("/{seatId:int}/confirm", async (int seatId, ConfirmRequest req, AppDbContext db, IConnectionMultiplexer redis) =>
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
        }
    }
}
