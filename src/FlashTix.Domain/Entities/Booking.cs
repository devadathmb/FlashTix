using FlashTix.Domain.Enums;

namespace FlashTix.Domain.Entities
{
    public class Booking
    {
        public int Id { get; set; }
        public int SeatId { get; set; }
        public required string UserId { get; set; }
        public required BookingStatus Status { get; set; }
        public required string IdempotencyKey { get; set; }
        public DateTimeOffset CreatedAtUtc { get; set; }

        public Seat? Seat { get; set; }
    }
}
