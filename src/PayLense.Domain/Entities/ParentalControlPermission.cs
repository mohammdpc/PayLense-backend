namespace PayLense.Domain.Entities;

public class ParentalControlPermission
{
    public Guid RelationshipId { get; set; }
    public bool CanViewTransactions { get; set; } = false;
    public bool CanManageLimits { get; set; } = false;
    public bool CanRestrictTransfers { get; set; } = false;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ParentalRelationship Relationship { get; set; } = null!;
}
