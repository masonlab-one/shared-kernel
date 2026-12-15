using MasonLab.SharedKernel.Entities.Interfaces;

namespace MasonLab.SharedKernel.Entities.Models;

/// <summary>The full entity: a time-ordered <see cref="Guid"/> id, soft delete and audit.</summary>
public abstract class Entity : IEntity
{
    /// <inheritdoc/>
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <inheritdoc/>
    public bool IsDeleted { get; set; }

    /// <inheritdoc/>
    public bool IsDefault { get; set; }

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
