using FlashTix.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlashTix.Infrastructure.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            if (await db.Events.AnyAsync())
            {
                return;
            }

            var concert = new Event()
            {
                Name = "Launch",
                Venue = "VIT",
                SaleStartsAtUtc = DateTimeOffset.UtcNow
            };

            for (char row = 'A'; row <= 'J'; row++)
            {
                for (int col = 1; col <= 10; col++)
                {
                    db.Seats.Add(new Seat
                    {
                        Event = concert,
                        Label = string.Concat(row, col),
                        Price = row <= 'C' ? 1500 : 800
                    }); 
                }
            }

            await db.SaveChangesAsync();
        }
    }
}
