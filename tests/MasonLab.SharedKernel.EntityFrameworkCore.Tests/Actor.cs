namespace MasonLab.SharedKernel.EntityFrameworkCore.Tests;

/// <summary>An accessor whose actor a test changes between saves.</summary>
internal sealed class Actor : IAuditActorAccessor
{
    public string? Name { get; set; }

    public string? CurrentActor => Name;
}
