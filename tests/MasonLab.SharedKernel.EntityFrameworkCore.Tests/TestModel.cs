using MasonLab.SharedKernel.Entities.Interfaces;
using MasonLab.SharedKernel.Entities.Models;
using MasonLab.SharedKernel.Events;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MasonLab.SharedKernel.EntityFrameworkCore.Tests;

public sealed class Order : AggregateEntity
{
    public string Number { get; set; } = "";

    public List<OrderLine> Lines { get; } = [];

    public void Place() => RaiseDomainEvent(new OrderPlaced(Number));

    public void Reserve() => RaiseDomainEvent(new StockReserved(Number));
}

public sealed class OrderLine : Entity
{
    public Guid OrderId { get; set; }

    public int Quantity { get; set; }
}

public sealed class LedgerLine : IAppendOnly
{
    public int Id { get; set; }

    public decimal Amount { get; set; }

    public string Memo { get; set; } = "";
}

public sealed record OrderPlaced(string Number) : IDomainEvent;

public sealed record StockReserved(string Number) : IInlineDomainEvent;

public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<LedgerLine> Ledger => Set<LedgerLine>();
}

/// <summary>An open in-memory SQLite database; the connection keeps it alive.</summary>
public sealed class Database : IDisposable
{
    public SqliteConnection Connection { get; } = new("DataSource=:memory:");

    public Database() => Connection.Open();

    public ShopContext Create(Action<DbContextOptionsBuilder> configure)
    {
        var builder = new DbContextOptionsBuilder<ShopContext>().UseSqlite(Connection);
        configure(builder);
        var context = new ShopContext(builder.Options);
        context.Database.EnsureCreated();
        return context;
    }

    public void Dispose() => Connection.Dispose();
}
