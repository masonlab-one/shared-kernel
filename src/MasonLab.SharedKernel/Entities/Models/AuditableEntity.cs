using MasonLab.SharedKernel.Entities.Interfaces;

namespace MasonLab.SharedKernel.Entities.Models;

/// <summary>An audited entity without an id or soft delete.</summary>
public abstract class AuditableEntity : IAuditableEntity
{
    /// <inheritdoc/>
    public string CreatedBy { get; set; } = string.Empty;

    /// <inheritdoc/>
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc/>
    public string? UpdatedBy { get; set; }

    /// <inheritdoc/>
    public DateTime? UpdatedAt { get; set; }

    /// <inheritdoc/>
    public string? DeletedBy { get; set; }

    /// <inheritdoc/>
    public DateTime? DeletedAt { get; set; }
}
