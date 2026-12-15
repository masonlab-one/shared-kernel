namespace MasonLab.SharedKernel.Entities.Interfaces;

/// <summary>
/// An entity that records who created, last changed and deleted it, and when. A save interceptor usually fills these, so
/// domain code that creates an entity does not have to know the current user.
/// </summary>
public interface IAuditableEntity
{
    /// <summary>Who created it; empty until the first save fills it.</summary>
    string CreatedBy { get; set; }

    /// <summary>When it was created (UTC).</summary>
    DateTime CreatedAt { get; set; }

    /// <summary>Who changed it last; null when never changed.</summary>
    string? UpdatedBy { get; set; }

    /// <summary>When it was changed last (UTC); null when never changed.</summary>
    DateTime? UpdatedAt { get; set; }

    /// <summary>Who soft-deleted it; null when not deleted.</summary>
    string? DeletedBy { get; set; }

    /// <summary>When it was soft-deleted (UTC); null when not deleted.</summary>
    DateTime? DeletedAt { get; set; }
}
