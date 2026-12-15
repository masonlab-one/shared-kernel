namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>The full entity: a <see cref="Guid"/> id, soft delete and audit.</summary>
public interface IEntity : IIdEntity, IBaseEntity, IAuditableEntity;
