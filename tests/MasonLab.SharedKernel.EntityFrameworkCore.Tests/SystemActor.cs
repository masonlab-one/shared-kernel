namespace MasonLab.SharedKernel.EntityFrameworkCore.Tests;

/// <summary>An accessor registered through dependency injection.</summary>
internal sealed class SystemActor : IAuditActorAccessor
{
    public string? CurrentActor => "system";
}
