namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>An entity that can be soft-deleted and is audited, without an id of its own.</summary>
public interface IBaseAuditableEntity : IBaseEntity, IAuditableEntity;
