using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MasonLab.SharedKernel.EntityFrameworkCore.Tests;

public sealed class AppendOnlyInterceptorTests : IDisposable
{
    private readonly Database _database = new();
    private readonly RecordingLoggerProvider _logs = new();

    private ShopContext Create() => _database.Create(options => options
        .AddAppendOnlyInterceptor()
        .UseLoggerFactory(LoggerFactory.Create(logging => logging.AddProvider(_logs))));

    private static async Task<ShopContext> Seeded(ShopContext context)
    {
        context.Ledger.AddRange(new LedgerLine { Id = 1, Amount = 10 }, new LedgerLine { Id = 2, Amount = 20 });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return context;
    }

    [Fact]
    public async Task Inserts_an_append_only_row()
    {
        await using var context = await Seeded(Create());

        (await context.Ledger.CountAsync(TestContext.Current.CancellationToken)).Should().Be(2);
    }

    [Fact]
    public async Task Refuses_an_update_and_names_the_row_and_the_column()
    {
        await using var context = await Seeded(Create());
        context.Ledger.Local.First().Amount = 99;

        var act = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("LedgerLine is append-only: refused 1 change(s). First: 1 Modified (Amount).");
    }

    [Fact]
    public async Task Refuses_an_update_on_the_synchronous_save_too()
    {
        await using var context = await Seeded(Create());
        context.Ledger.Local.First().Memo = "fix";

        var act = () => context.SaveChanges();

        act.Should().Throw<InvalidOperationException>().WithMessage("*append-only*");
    }

    [Fact]
    public async Task Refuses_a_delete()
    {
        await using var context = await Seeded(Create());
        context.Ledger.Remove(context.Ledger.Local.First());

        var act = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*First: 1 Deleted (row deleted).");
    }

    [Fact]
    public async Task Logs_every_offending_row_at_error_before_throwing()
    {
        await using var context = await Seeded(Create());
        foreach (var line in context.Ledger.Local)
        {
            line.Amount += 1;
        }

        var act = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*refused 2 change(s)*");
        _logs.Errors.Should().HaveCount(2).And.AllSatisfy(message => message.Should().Contain("LedgerLine"));
    }

    [Fact]
    public async Task Refuses_a_change_made_with_change_detection_off()
    {
        await using var context = await Seeded(Create());
        context.ChangeTracker.AutoDetectChangesEnabled = false;
        context.Ledger.Local.First().Amount = 99;

        var act = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Leaves_entities_that_are_not_append_only_alone()
    {
        await using var context = await Seeded(Create());
        var order = new Order { Number = "A-1" };
        context.Orders.Add(order);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        order.Number = "A-2";
        context.Orders.Remove(order);
        var act = () => context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task A_set_based_delete_is_not_refused_which_is_how_a_purge_removes_rows()
    {
        await using var context = await Seeded(Create());

        var removed = await context.Ledger.Where(line => line.Amount < 15)
            .ExecuteDeleteAsync(TestContext.Current.CancellationToken);

        removed.Should().Be(1);
    }

    [Fact]
    public void Without_a_logger_factory_it_still_refuses()
    {
        using var context = _database.Create(options => options.AddAppendOnlyInterceptor());
        context.Ledger.Add(new LedgerLine { Id = 1, Amount = 1 });
        context.SaveChanges();
        context.Ledger.Local.First().Amount = 2;

        var act = () => context.SaveChanges();

        act.Should().Throw<InvalidOperationException>();
    }

    public void Dispose()
    {
        _database.Dispose();
        _logs.Dispose();
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
    {
        public List<string> Errors { get; } = [];

        public ILogger CreateLogger(string categoryName) =>
            categoryName == typeof(AppendOnlyInterceptor).FullName ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
            {
                Errors.Add(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }
}
