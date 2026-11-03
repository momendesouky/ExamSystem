namespace Domain.Entities.IdentityModule
{
    public class RefreshToken : BaseEntity<int>
    {
        // Only the SHA-256 hash of the real token is stored, never the raw token itself.
        public string Token { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }
        public DateTime ExpiresOn { get; set; }
        public DateTime? RevokedOn { get; set; }

        // Hash of the token that replaced this one during rotation (set when referencing).
        public string? ReplacedByToken { get; set; }

        public AppUser? User { get; set; }

        public bool IsExpired => DateTime.UtcNow >= ExpiresOn;
        public bool IsRevoked => RevokedOn is not null;
        public bool IsActive => !IsExpired && !IsRevoked;
    }
}
