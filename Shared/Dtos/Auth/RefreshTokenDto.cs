namespace Shared.Dtos
{
    public record RefreshTokenDto
    {
        public string Token { get; set; } = string.Empty;
    }
}
