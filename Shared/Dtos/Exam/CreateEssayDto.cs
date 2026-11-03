namespace Shared.Dtos
{
    
    public record CreateEssayDto
    {
        public string Text { get; set; } = string.Empty;
        public decimal Points { get; set; }
    }
}
