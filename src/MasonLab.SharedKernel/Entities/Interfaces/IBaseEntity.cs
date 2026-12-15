namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>An entity that can be soft-deleted, and marked as a default the app seeds and protects.</summary>
public interface IBaseEntity
{
    /// <summary>True once soft-deleted: kept in storage, hidden from normal queries.</summary>
    bool IsDeleted { get; set; }

    /// <summary>True for a row the app treats as a built-in default.</summary>
    bool IsDefault { get; set; }
}
