namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>An entity with a <see cref="Guid"/> id that can be soft-deleted, not audited.</summary>
public interface IBaseIdEntity : IBaseEntity, IIdEntity;
