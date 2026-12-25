using MasonLab.SharedKernel.Entities.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>
/// Stamps the audit times of every <see cref="IAuditableEntity"/> on save, from one reading of the
/// <see cref="TimeProvider"/>, and the actor when an <see cref="IAuditActorAccessor"/> names one, so no handler stamps
/// them by hand:
/// <list type="bullet">
/// <item><b>Added</b>: sets <see cref="IAuditableEntity.CreatedAt"/> and <see cref="IAuditableEntity.CreatedBy"/> when
/// they are unset, so a value given on purpose (seed data, an import) is kept.</item>
/// <item><b>Modified</b>: sets <see cref="IAuditableEntity.UpdatedAt"/>, and <see cref="IAuditableEntity.UpdatedBy"/>
/// unless this save changes it; and when the entity is an <see cref="IBaseEntity"/> whose
/// <see cref="IBaseEntity.IsDeleted"/> just turned true, sets <see cref="IAuditableEntity.DeletedAt"/>, and
/// <see cref="IAuditableEntity.DeletedBy"/> unless this save changes it (a soft delete).</item>
/// </list>
/// Without an accessor, or when it names no actor, the <c>*By</c> members are left alone.
/// Writes that bypass the change tracker (<c>ExecuteUpdate</c>, raw SQL) are not stamped. Thread-safe and stateless, so
/// one instance serves every context, pooled ones too.
/// </summary>
/// <param name="timeProvider">The clock.</param>
/// <param name="actors">Who is saving; null to stamp times only.</param>
public sealed class AuditableSaveChangesInterceptor(TimeProvider timeProvider, IAuditActorAccessor? actors) : SaveChangesInterceptor
{
    /// <summary>Stamps times only.</summary>
    /// <param name="timeProvider">The clock.</param>
    public AuditableSaveChangesInterceptor(TimeProvider timeProvider)
        : this(timeProvider, null)
    {
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        // Interceptors run before the save's own change detection: detect now, so an edit made through a navigation
        // property is Modified here too.
        context.ChangeTracker.DetectChanges();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var actor = actors?.CurrentActor;
        if (string.IsNullOrEmpty(actor))
        {
            actor = null;
        }

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAt == default)
                    {
                        entry.Entity.CreatedAt = now;
                    }

                    if (actor is not null && string.IsNullOrEmpty(entry.Entity.CreatedBy))
                    {
                        entry.Entity.CreatedBy = actor;
                    }

                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    if (actor is not null && !entry.Property(nameof(IAuditableEntity.UpdatedBy)).IsModified)
                    {
                        entry.Entity.UpdatedBy = actor;
                    }

                    if (entry.Entity is IBaseEntity { IsDeleted: true }
                        && entry.Property(nameof(IBaseEntity.IsDeleted)).IsModified)
                    {
                        entry.Entity.DeletedAt = now;
                        if (actor is not null && !entry.Property(nameof(IAuditableEntity.DeletedBy)).IsModified)
                        {
                            entry.Entity.DeletedBy = actor;
                        }
                    }

                    break;
            }
        }
    }
}
