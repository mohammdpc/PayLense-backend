namespace PayLense.Domain.Entities;

public class ParentalControlLimit
{
    public Guid LimitId { get; set; } = Guid.NewGuid();
    public Guid RelationshipId { get; set; }
    public int? CategoryId { get; set; }
    public string LimitType { get; set; } = "Spending"; // Spending/Transfer
    public decimal LimitAmount { get; set; }
    public string Currency { get; set; } = "EGP";
    public string PeriodType { get; set; } = "Monthly"; // Daily/Weekly/Monthly
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ParentalRelationship Relationship { get; set; } = null!;
    public Category? Category { get; set; }
}
