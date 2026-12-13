
using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class EmailMessage : BaseEntity
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public int? SystemLookupId { get; set; }

    public string ToEmail { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public int RetryCount { get; set; } = 0;

    public DateTime? NextAttemptAt { get; set; }

    public DateTime? SentAt { get; set; }

    public string? LastError { get; set; }

    // Navigation Properties
    public User? User { get; set; }

    public SystemLookup? SystemLookup { get; set; }
}
