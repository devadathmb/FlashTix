namespace FlashTix.Domain.Entities
{
    public class Seat
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public string Label { get; set; } = "";
        public decimal Price { get; set; }

        public Event? Event { get; set; }

    }
}