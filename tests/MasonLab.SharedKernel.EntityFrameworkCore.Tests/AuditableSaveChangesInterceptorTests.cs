using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace MasonLab.SharedKernel.EntityFrameworkCore.Tests;

public sealed class AuditableSaveChangesInterceptorTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
    private readonly Database _database = new();
    private readonly FakeTimeProvider _clock = new(Start);

    [Fact]
    public async Task Stamps_CreatedAt_from_the_clock_on_insert()
    {
        await using var context = _database.Create(options => options.AddAuditableInterceptor(_clock));
        var order = new Order { Number = "A-1" };

        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.CreatedAt.Should().Be(Start.UtcDateTime);
        order.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task Keeps_a_CreatedAt_set_on_purpose()
    {
        await using var context = _database.Create(options => options.AddAuditableInterceptor(_clock));
        var imported = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var order = new Order { Number = "A-1", CreatedAt = imported };

        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.CreatedAt.Should().Be(imported);
    }

    [Fact]
    public async Task Stamps_UpdatedAt_on_modify_with_the_synchronous_save_too()
    {
        await using var context = _database.Create(options => options.AddAuditableInterceptor(_clock));
        var order = new Order { Number = "A-1" };
        context.Orders.Add(order);
        context.SaveChanges();

        _clock.Advance(TimeSpan.FromMinutes(5));
        order.Number = "A-2";
        context.SaveChanges();

        order.CreatedAt.Should().Be(Start.UtcDateTime);
        order.UpdatedAt.Should().Be(Start.AddMinutes(5).UtcDateTime);
        order.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Stamps_DeletedAt_when_IsDeleted_turns_true()
    {
        await using var context = _database.Create(options => options.AddAuditableInterceptor(_clock));
        var order = new Order { Number = "A-1" };
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _clock.Advance(TimeSpan.FromHours(1));
        order.IsDeleted = true;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.DeletedAt.Should().Be(Start.AddHours(1).UtcDateTime);
        order.UpdatedAt.Should().Be(Start.AddHours(1).UtcDateTime);
    }

    [Fact]
    public async Task Leaves_DeletedAt_alone_on_a_later_edit_of_a_deleted_row()
    {
        await using var context = _database.Create(options => options.AddAuditableInterceptor(_clock));
        var order = new Order { Number = "A-1", IsDeleted = true };
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _clock.Advance(TimeSpan.FromDays(1));
        order.Number = "A-2";
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Stamps_a_child_changed_through_a_navigation()
    {
        await using var context = _database.Create(options => options.AddAuditableInterceptor(_clock));
        var order = new Order { Number = "A-1" };
        order.Lines.Add(new OrderLine { Quantity = 1 });
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _clock.Advance(TimeSpan.FromMinutes(1));
        context.ChangeTracker.AutoDetectChangesEnabled = false;
        order.Lines[0].Quantity = 2;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.Lines[0].UpdatedAt.Should().Be(Start.AddMinutes(1).UtcDateTime);
    }

    [Fact]
    public async Task The_registered_interceptor_reads_the_registered_clock()
    {
        var services = new ServiceCollection()
            .AddSingleton<TimeProvider>(_clock)
            .AddAuditableSaveChangesInterceptor()
            .AddDbContext<ShopContext>((provider, options) => options
                .UseSqlite(_database.Connection)
                .AddAuditableInterceptor(provider));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopContext>();
        await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        var order = new Order { Number = "A-1" };

        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.CreatedAt.Should().Be(Start.UtcDateTime);
        var act = () => context.Ledger.Add(new LedgerLine { Amount = 1 }).Context.SaveChanges();
        act.Should().NotThrow("the append-only guard comes with it and only refuses changes");
    }

    [Fact]
    public void Registering_without_a_clock_uses_the_system_clock()
    {
        using var provider = new ServiceCollection().AddAuditableSaveChangesInterceptor().BuildServiceProvider();

        provider.GetRequiredService<TimeProvider>().Should().BeSameAs(TimeProvider.System);
        provider.GetRequiredService<AuditableSaveChangesInterceptor>().Should().NotBeNull();
    }

    [Fact]
    public async Task Fills_CreatedBy_UpdatedBy_and_DeletedBy_from_the_actor()
    {
        var actor = new Actor { Name = "user-1" };
        await using var context = _database.Create(options => options.AddInterceptors(new AuditableSaveChangesInterceptor(_clock, actor)));
        var order = new Order { Number = "A-1" };
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        actor.Name = "user-2";
        order.Number = "A-2";
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        actor.Name = "user-3";
        order.IsDeleted = true;
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.CreatedBy.Should().Be("user-1");
        order.UpdatedBy.Should().Be("user-3");
        order.DeletedBy.Should().Be("user-3");
    }

    [Fact]
    public async Task Keeps_actors_set_on_purpose_and_leaves_them_alone_without_an_actor()
    {
        var actor = new Actor { Name = "user-1" };
        await using var context = _database.Create(options => options.AddInterceptors(new AuditableSaveChangesInterceptor(_clock, actor)));
        var order = new Order { Number = "A-1", CreatedBy = "importer" };
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.IsDeleted = true;
        order.UpdatedBy = "support";
        order.DeletedBy = "support";
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        actor.Name = null;
        order.Number = "A-2";
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.CreatedBy.Should().Be("importer");
        order.UpdatedBy.Should().Be("support");
        order.DeletedBy.Should().Be("support");
    }

    [Fact]
    public async Task Registering_an_accessor_fills_the_actor_through_the_service_provider()
    {
        var services = new ServiceCollection()
            .AddSingleton<TimeProvider>(_clock)
            .AddAuditableSaveChangesInterceptor<SystemActor>()
            .AddDbContext<ShopContext>((provider, options) => options
                .UseSqlite(_database.Connection)
                .AddAuditableInterceptor(provider));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ShopContext>();
        await context.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        var order = new Order { Number = "A-1" };

        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.CreatedBy.Should().Be("system");
    }

    public void Dispose() => _database.Dispose();
}
