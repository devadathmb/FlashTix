namespace FlashTix.Api.DTOs
{
    public record ConfirmRequest
    (
        string UserId,
        string IdempotencyKey
    );
}
