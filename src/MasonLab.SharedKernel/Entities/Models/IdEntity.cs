using MasonLab.SharedKernel.Entities.Interfaces;

namespace MasonLab.SharedKernel.Entities.Models;

/// <summary>An entity with a time-ordered <see cref="Guid"/> id and nothing else.</summary>
public abstract class IdEntity : IIdEntity
{
    /// <inheritdoc/>
    public Guid Id { get; set; } = Guid.CreateVersion7();
}
