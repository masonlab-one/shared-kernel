using MasonLab.SharedKernel.Entities.Interfaces;

namespace MasonLab.SharedKernel.Entities.Models;

/// <summary>An entity with a time-ordered <see cref="Guid"/> id that can be soft-deleted, not audited.</summary>
public abstract class BaseIdEntity : IBaseIdEntity
{
    /// <inheritdoc/>
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <inheritdoc/>
    public bool IsDeleted { get; set; }

    /// <inheritdoc/>
    public bool IsDefault { get; set; }
}
