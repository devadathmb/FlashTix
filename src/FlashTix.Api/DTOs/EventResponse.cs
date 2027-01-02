namespace FlashTix.Api.DTOs
{
    public record EventResponse
    (
        int Id,
        string Name,
        string Venue,
        DateTimeOffset StartsAtUtc
    );
}
