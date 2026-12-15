namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>Marks an entity that is only ever inserted: never updated or deleted, so it carries no audit of changes.</summary>
public interface IAppendOnly;
