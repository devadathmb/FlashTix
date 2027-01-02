using FlashTix.Api.DTOs;
using FlashTix.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Text.Json;

namespace FlashTix.Api.Endpoints
{
    public static class EventEndpoints
    {
        public static void MapEventEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/events");

            //GET for lising all the events
            group.MapGet("/", async (AppDbContext db, IConnectionMultiplexer redis) =>
            {
                var cache = redis.GetDatabase();
                var cached = await cache.StringGetAsync("events:all");
                if (cached.HasValue)
                {
                    return Results.Ok(JsonSerializer.Deserialize<List<EventResponse>>((string)cached!));

                }


                var events = await db.Events
                    .OrderBy(e => e.SaleStartsAtUtc)
                    .Select(e => new EventResponse(e.Id, e.Name, e.Venue, e.SaleStartsAtUtc))
                    .ToListAsync();

                var json = JsonSerializer.Serialize(events);
                await cache.StringSetAsync("events:all", json, TimeSpan.FromSeconds(60));

                return Results.Ok(events);
            });

            //GET for returning a specific event by ID
            group.MapGet("/{id:int}", async (int id, AppDbContext db, IConnectionMultiplexer redis) =>
            {
                var cache = redis.GetDatabase();
                var cached = await cache.StringGetAsync($"events:{id}");
                if (cached.HasValue)
                {
                    return Results.Ok(JsonSerializer.Deserialize<EventResponse>((string)cached!));
                }

                var evt = await db.Events
                    .Where(e => e.Id == id)
                    .Select(e => new EventResponse(e.Id, e.Name, e.Venue, e.SaleStartsAtUtc))
                    .FirstOrDefaultAsync();
                if (evt is null) return Results.NotFound();

                var json = JsonSerializer.Serialize(evt);
                await cache.StringSetAsync($"events:{id}", json, TimeSpan.FromSeconds(60));

                return Results.Ok(evt);
            });

            //GET seats in an event
            group.MapGet("/{id:int}/seats", async (int id, AppDbContext db) =>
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




        }
    }
}
