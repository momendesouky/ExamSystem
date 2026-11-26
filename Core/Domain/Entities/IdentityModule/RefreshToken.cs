namespace Domain.Entities.IdentityModule
{
    public class RefreshToken : BaseEntity<int>
    {
        public string Token { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public DateTime CreatedOn { get; set; }
        public DateTime ExpiresOn { get; set; }
        public DateTime? RevokedOn { get; set; }
        public string? ReplacedByToken { get; set; }
        public AppUser? User { get; set; }
        public bool IsExpired => DateTime.UtcNow >= ExpiresOn;
        public bool IsRevoked => RevokedOn is not null;
        public bool IsActive => !IsExpired && !IsRevoked;
    }
}
