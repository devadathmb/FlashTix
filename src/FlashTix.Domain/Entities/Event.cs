namespace FlashTix.Domain.Entities
{
    public class Event
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Venue { get; set; } = "";
        public DateTimeOffset SaleStartsAtUtc { get; set; }

        public List<Seat> Seats { get; set; } = [];
    }
}
