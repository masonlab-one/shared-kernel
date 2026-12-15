using MasonLab.SharedKernel.Entities.Interfaces;

namespace MasonLab.SharedKernel.Entities.Models;

/// <summary>An entity that can be soft-deleted, without an id or audit.</summary>
public abstract class BaseEntity : IBaseEntity
{
    /// <inheritdoc/>
    public bool IsDeleted { get; set; }

    /// <inheritdoc/>
    public bool IsDefault { get; set; }
}
