namespace FlashTix.Api.DTOs
{
    public record SeatResponse
    (
        int Id,
        string Label,
        decimal Price
    );
}
