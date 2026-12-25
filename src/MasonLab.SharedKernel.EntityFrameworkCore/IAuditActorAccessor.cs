namespace MasonLab.SharedKernel.EntityFrameworkCore;

/// <summary>
/// Tells the <see cref="AuditableSaveChangesInterceptor"/> who is saving, so it fills the <c>*By</c> members of
/// <see cref="Entities.Interfaces.IAuditableEntity"/> too. The interceptor is a singleton, so the accessor is one as well
/// and reads ambient state, such as <c>IHttpContextAccessor</c> or an <see cref="AsyncLocal{T}"/>.
/// </summary>
public interface IAuditActorAccessor
{
    /// <summary>The actor to record (a user id, a user name, or a system name such as <c>"system"</c>), or null or empty to
    /// leave the <c>*By</c> members alone. Read once per save.</summary>
    string? CurrentActor { get; }
}
