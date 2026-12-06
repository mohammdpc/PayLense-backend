namespace PayLense.Domain.Entities;

public class ParentalRelationship
{
    public Guid RelationshipId { get; set; } = Guid.NewGuid();
    public string GuardianUserId { get; set; } = string.Empty;
    public string ChildUserId { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending/Active/Rejected/Revoked
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    public ParentalControlPermission? Permissions { get; set; }
    public ICollection<ParentalControlLimit> Limits { get; set; } = new List<ParentalControlLimit>();
}
