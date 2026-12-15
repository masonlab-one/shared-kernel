using System.ComponentModel.DataAnnotations.Schema;
using AwesomeAssertions;
using MasonLab.SharedKernel.Entities.Extensions;
using MasonLab.SharedKernel.Entities.Interfaces;
using MasonLab.SharedKernel.Entities.Models;
using MasonLab.SharedKernel.Events;

namespace MasonLab.SharedKernel.Tests;

/// <summary>Ids are time-ordered version 7 GUIDs, audit fields need no creator up front, and aggregates collect events.</summary>
public sealed class EntityTests
{
    private sealed class Order : AggregateEntity;

    private sealed class Line : IdAggregateEntity;

    private sealed class Tag : BaseIdEntity;

    private sealed record OrderPlaced(Guid OrderId) : IDomainEvent;

    private sealed class Outbox : HasDomainEventsBase;

    [Fact]
    public void A_new_entity_gets_a_version_7_id_and_an_empty_audit()
    {
        var order = new Order();

        order.Id.Should().NotBe(Guid.Empty);
        order.Id.ToString()[14].Should().Be('7', "the version nibble is 7");
        "89ab".Should().Contain(order.Id.ToString()[19].ToString(), "the variant is RFC 9562");
        order.CreatedBy.Should().BeEmpty("a save interceptor fills it, so domain code need not know the user");
        order.IsDeleted.Should().BeFalse();
        order.Should().BeAssignableTo<IEntity>();
    }

    [Fact]
    public void WithId_sets_a_given_id_and_keeps_the_generated_one_otherwise()
    {
        var chosen = Guid.CreateVersion7();
        var generated = new Order();
        var original = generated.Id;

        new Order().WithId(chosen).Id.Should().Be(chosen);
        generated.WithId(null).Id.Should().Be(original);
    }

    [Fact]
    public void Version_7_ids_sort_by_creation_time()
    {
        var first = new Tag().Id;
        Thread.Sleep(5);
        var second = new Tag().Id;

        string.CompareOrdinal(first.ToString(), second.ToString()).Should().BeNegative();
    }

    [Fact]
    public void An_aggregate_collects_events_until_they_are_cleared()
    {
        var order = new Order();
        var line = new Line();
        var outbox = new Outbox();

        order.RaiseDomainEvent(new OrderPlaced(order.Id));
        line.RaiseDomainEvent(new OrderPlaced(order.Id));
        outbox.RaiseDomainEvent(new OrderPlaced(order.Id));

        order.DomainEvents.Should().ContainSingle().Which.Should().Be(new OrderPlaced(order.Id));
        line.DomainEvents.Should().ContainSingle();
        outbox.DomainEvents.Should().ContainSingle();
        order.ClearDomainEvents();
        order.DomainEvents.Should().BeEmpty();
        FluentActions.Invoking(() => order.RaiseDomainEvent(null!)).Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(typeof(AggregateEntity))]
    [InlineData(typeof(IdAggregateEntity))]
    public void The_event_list_is_never_mapped(Type aggregate) =>
        aggregate.GetProperty(nameof(IHasDomainEvents.DomainEvents))!
            .GetCustomAttributes(typeof(NotMappedAttribute), inherit: true).Should().ContainSingle();
}
