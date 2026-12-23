using AwesomeAssertions;
using MasonLab.SharedKernel.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MasonLab.SharedKernel.EntityFrameworkCore.Tests;

public sealed class DomainEventDispatchInterceptorTests : IAsyncDisposable
{
    // A file database: every context opens its own connection, so contexts can save at the same time.
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"domain-events-{Guid.NewGuid():N}.db");
    private readonly ServiceProvider _provider;
    private readonly RecordingDispatcher.Log _log = new();

    public DomainEventDispatchInterceptorTests()
    {
        _provider = new ServiceCollection()
            .AddSingleton(_log)
            .AddDomainEventDispatch<RecordingDispatcher>()
            .AddDbContext<ShopContext>((provider, options) => options
                .UseSqlite($"Data Source={_file};Pooling=False")
                .AddDomainEventInterceptor(provider))
            .BuildServiceProvider();
        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ShopContext>().Database.EnsureCreated();
    }

    private Task<(AsyncServiceScope Scope, ShopContext Context)> Context()
    {
        var scope = _provider.CreateAsyncScope();
        return Task.FromResult((scope, scope.ServiceProvider.GetRequiredService<ShopContext>()));
    }

    [Fact]
    public async Task Dispatches_the_raised_events_after_the_commit_and_clears_them()
    {
        var (scope, context) = await Context();
        await using var _ = scope;
        var order = new Order { Number = "A-1" };
        order.Place();
        order.Reserve();
        context.Orders.Add(order);

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _log.Batches.Should().ContainSingle().Which.Should().Equal(new OrderPlaced("A-1"), new StockReserved("A-1"));
        _log.Batches[0].OfType<IInlineDomainEvent>().Should().ContainSingle("inline events are marked for the dispatcher");
        _log.SawCommittedRow.Should().BeTrue("the dispatcher runs after the commit, in its own scope");
        order.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task A_save_without_events_dispatches_nothing()
    {
        var (scope, context) = await Context();
        await using var _ = scope;
        context.Orders.Add(new Order { Number = "A-1" });

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _log.Batches.Should().BeEmpty();
    }

    [Fact]
    public async Task A_failed_save_dispatches_nothing_and_the_next_save_does_not_resend()
    {
        var (scope, context) = await Context();
        await using var _ = scope;
        var first = new Order { Number = "A-1" };
        context.Orders.Add(first);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var clash = new Order { Number = "A-2" };
        clash.Place();
        context.Entry(clash).Property(o => o.Id).CurrentValue = first.Id;
        context.Entry(first).State = EntityState.Detached;
        context.Orders.Add(clash);
        var act = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);
        await act.Should().ThrowAsync<DbUpdateException>();

        context.Entry(clash).State = EntityState.Detached;
        context.Orders.Add(new Order { Number = "A-3" });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        _log.Batches.Should().BeEmpty();
    }

    [Fact]
    public async Task The_synchronous_save_leaves_the_events_on_the_entity()
    {
        var (scope, context) = await Context();
        await using var _ = scope;
        var order = new Order { Number = "A-1" };
        order.Place();
        context.Orders.Add(order);

        context.SaveChanges();

        _log.Batches.Should().BeEmpty();
        order.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public async Task Concurrent_contexts_keep_their_own_events()
    {
        async Task Save(string number)
        {
            var (scope, context) = await Context();
            await using var _ = scope;
            var order = new Order { Number = number };
            order.Place();
            context.Orders.Add(order);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() => Save($"N-{i}"), TestContext.Current.CancellationToken)));

        _log.Batches.Should().HaveCount(8).And.AllSatisfy(batch => batch.Should().ContainSingle());
        _log.Batches.SelectMany(batch => batch).Cast<OrderPlaced>().Select(e => e.Number).Should().OnlyHaveUniqueItems();
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        File.Delete(_file);
    }

    private sealed class RecordingDispatcher(RecordingDispatcher.Log log, ShopContext context) : IDomainEventDispatcher
    {
        public async Task DispatchAsync(IReadOnlyList<IDomainEvent> domainEvents, CancellationToken cancellationToken)
        {
            if (domainEvents.OfType<OrderPlaced>().FirstOrDefault() is { } placed)
            {
                log.SawCommittedRow = await context.Orders.AnyAsync(o => o.Number == placed.Number, cancellationToken);
            }

            lock (log.Batches)
            {
                log.Batches.Add(domainEvents);
            }
        }

        public sealed class Log
        {
            public List<IReadOnlyList<IDomainEvent>> Batches { get; } = [];

            public bool SawCommittedRow { get; set; }
        }
    }
}
