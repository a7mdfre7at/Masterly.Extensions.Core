using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

public sealed class ObjectComparisonTests
{
    [Fact]
    public void CompareProperties_WhenNothingChanged_ShouldReturnEmpty()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void CompareProperties_WhenComparedWithItself_ShouldReturnEmpty()
    {
        // Arrange
        Customer customer = CreateCustomer();

        // Act
        IReadOnlyList<PropertyChange> result = customer.CompareProperties(customer);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void CompareProperties_WhenScalarChanged_ShouldReportOldAndNewValues()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Email = "b@x.com";

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        PropertyChange change = result.Should().ContainSingle().Subject;
        change.PropertyName.Should().Be("Email");
        change.OldValue.Should().Be("a@x.com");
        change.NewValue.Should().Be("b@x.com");
    }

    [Fact]
    public void CompareProperties_WhenSeveralPropertiesChanged_ShouldReportThemInDeclarationOrder()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Age = 41;
        after.Email = "b@x.com";

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        result.Select(change => change.PropertyName).Should().Equal("Email", "Age");
    }

    [Fact]
    public void CompareProperties_WhenCollectionHasEqualItemsInADifferentInstance_ShouldReportNoChange()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Tags = new List<string>(before.Tags);

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void CompareProperties_WhenCollectionItemChanged_ShouldReportTheCollection()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Tags[1] = "gold";

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        PropertyChange change = result.Should().ContainSingle().Subject;
        change.PropertyName.Should().Be("Tags");
        change.ToString().Should().Be("Tags: [\"vip\", \"new\"] -> [\"vip\", \"gold\"]");
    }

    [Fact]
    public void CompareProperties_WhenCollectionLengthChanged_ShouldReportTheCollection()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Tags.Add("extra");

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        result.Should().ContainSingle().Which.PropertyName.Should().Be("Tags");
    }

    [Fact]
    public void CompareProperties_WhenNestedPropertyChanged_ShouldReportDottedPath()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Address!.City = "Irbid";

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        PropertyChange change = result.Should().ContainSingle().Subject;
        change.PropertyName.Should().Be("Address.City");
        change.ToString().Should().Be("Address.City: \"Amman\" -> \"Irbid\"");
    }

    [Fact]
    public void CompareProperties_WhenNestedObjectWasNull_ShouldReportTheParentProperty()
    {
        // Arrange
        Customer before = CreateCustomer();
        before.Address = null;
        Customer after = CreateCustomer();

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        PropertyChange change = result.Should().ContainSingle().Subject;
        change.PropertyName.Should().Be("Address");
        change.OldValue.Should().BeNull();
        change.NewValue.Should().BeSameAs(after.Address);
    }

    [Fact]
    public void CompareProperties_WhenComparedWithDeepClone_ShouldReturnEmpty()
    {
        // Arrange
        Customer customer = CreateCustomer();

        // Act
        IReadOnlyList<PropertyChange> result = customer.CompareProperties(customer.DeepClone());

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void CompareProperties_WhenCollectionOfObjectsIsDeepCloned_ShouldReturnEmpty()
    {
        // Arrange
        Order order = new Order
        {
            Lines = new List<OrderLine> { new OrderLine { Sku = "A-1", Quantity = 2 } },
        };

        // Act
        IReadOnlyList<PropertyChange> result = order.CompareProperties(order.DeepClone());

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void CompareProperties_WhenDateOnlyChanged_ShouldReportThePropertyItself()
    {
        // Arrange
        Appointment before = new Appointment { Day = new DateOnly(2024, 1, 1) };
        Appointment after = new Appointment { Day = new DateOnly(2024, 1, 2) };

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        result.Should().ContainSingle().Which.PropertyName.Should().Be("Day");
    }

    [Fact]
    public void CompareProperties_WhenRuntimeTypesMatch_ShouldCompareDerivedProperties()
    {
        // Arrange
        Shape before = new Circle { Name = "c", Radius = 1 };
        Shape after = new Circle { Name = "c", Radius = 2 };

        // Act
        IReadOnlyList<PropertyChange> result = before.CompareProperties(after);

        // Assert
        result.Should().ContainSingle().Which.PropertyName.Should().Be("Radius");
    }

    [Fact]
    public void CompareProperties_WhenObjectsContainACycle_ShouldThrowInvalidOperationException()
    {
        // Arrange
        Node before = new Node { Name = "a" };
        before.Next = before;
        Node after = new Node { Name = "a" };
        after.Next = after;

        // Act
        Action act = () => before.CompareProperties(after);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CompareProperties_WhenBeforeIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer before = null!;

        // Act
        Action act = () => before.CompareProperties(CreateCustomer());

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("before");
    }

    [Fact]
    public void CompareProperties_WhenAfterIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer after = null!;

        // Act
        Action act = () => CreateCustomer().CompareProperties(after);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("after");
    }

    [Fact]
    public void PropertyChangeToString_WhenValuesAreStrings_ShouldQuoteThem()
    {
        // Arrange
        PropertyChange change = new PropertyChange("Email", "a@x.com", "b@x.com");

        // Act
        string result = change.ToString();

        // Assert
        result.Should().Be("Email: \"a@x.com\" -> \"b@x.com\"");
    }

    [Fact]
    public void PropertyChangeToString_WhenValueIsNull_ShouldWriteNull()
    {
        // Arrange
        PropertyChange change = new PropertyChange("Phone", null, "123");

        // Act
        string result = change.ToString();

        // Assert
        result.Should().Be("Phone: null -> \"123\"");
    }

    [Fact]
    public void PropertyChangeToString_WhenValuesAreNumbers_ShouldUseInvariantCulture()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        PropertyChange change = new PropertyChange("Price", 1234.5m, 2.25);

        // Act
        string result = change.ToString();

        // Assert
        result.Should().Be("Price: 1234.5 -> 2.25");
    }

    [Fact]
    public void PropertyChangeToString_WhenValuesAreCollections_ShouldListTheItems()
    {
        // Arrange
        PropertyChange change = new PropertyChange("Tags", new[] { "a", "b" }, new object?[] { 1.5, null });

        // Act
        string result = change.ToString();

        // Assert
        result.Should().Be("Tags: [\"a\", \"b\"] -> [1.5, null]");
    }

    [Fact]
    public void PropertyChange_WhenPropertyNameIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => _ = new PropertyChange(null!, 1, 2);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("propertyName");
    }

    [Fact]
    public void DeepClone_WhenCopyIsMutated_ShouldNotAffectTheOriginal()
    {
        // Arrange
        Customer original = CreateCustomer();

        // Act
        Customer copy = original.DeepClone();
        copy.Tags.Add("changed");
        copy.Address!.City = "Irbid";

        // Assert
        copy.Should().NotBeSameAs(original);
        original.Tags.Should().Equal("vip", "new");
        original.Address!.City.Should().Be("Amman");
    }

    [Fact]
    public void DeepClone_WhenCalled_ShouldCopyEveryValue()
    {
        // Arrange
        Customer original = CreateCustomer();

        // Act
        Customer copy = original.DeepClone();

        // Assert
        copy.Should().BeEquivalentTo(original);
        copy.Address.Should().NotBeSameAs(original.Address);
        copy.Tags.Should().NotBeSameAs(original.Tags);
    }

    [Fact]
    public void DeepClone_WhenStaticTypeIsABaseType_ShouldPreserveTheRuntimeType()
    {
        // Arrange
        Shape original = new Circle { Name = "wheel", Radius = 3 };

        // Act
        Shape copy = original.DeepClone();

        // Assert
        Circle circle = copy.Should().BeOfType<Circle>().Subject;
        circle.Radius.Should().Be(3);
        circle.Name.Should().Be("wheel");
    }

    [Fact]
    public void DeepClone_WhenTypeIsAPositionalRecord_ShouldCreateAnEqualCopy()
    {
        // Arrange
        Point original = new Point(1, 2, new List<string> { "origin" });

        // Act
        Point copy = original.DeepClone();

        // Assert
        copy.Should().NotBeSameAs(original);
        copy.X.Should().Be(1);
        copy.Y.Should().Be(2);
        copy.Labels.Should().Equal("origin").And.NotBeSameAs(original.Labels);
    }

    [Fact]
    public void DeepClone_WhenTypeHasPublicFields_ShouldCopyThem()
    {
        // Arrange
        Counter original = new Counter { Count = 5 };
        original.Values.Add(9);

        // Act
        Counter copy = original.DeepClone();

        // Assert
        copy.Count.Should().Be(5);
        copy.Values.Should().Equal(9).And.NotBeSameAs(original.Values);
    }

    [Fact]
    public void DeepClone_WhenGraphContainsACycle_ShouldThrowJsonException()
    {
        // Arrange
        Node node = new Node { Name = "loop" };
        node.Next = node;

        // Act
        Action act = () => node.DeepClone();

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void DeepClone_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer source = null!;

        // Act
        Action act = () => source.DeepClone();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void DeepClone_WhenPropertyHasPrivateSetter_ShouldCopyItsValue()
    {
        // Arrange
        Account original = new Account("Ann");

        // Act
        Account copy = original.DeepClone();

        // Assert
        copy.Owner.Should().Be("Ann");
    }

    [Fact]
    public void DeepClone_WhenCollectionPropertyIsGetOnly_ShouldCopyItsItems()
    {
        // Arrange
        Account original = new Account("Ann");
        original.Roles.Add("admin");

        // Act
        Account copy = original.DeepClone();

        // Assert
        copy.Roles.Should().Equal("admin");
    }

    private static Customer CreateCustomer()
    {
        return new Customer
        {
            Email = "a@x.com",
            Age = 40,
            Tags = new List<string> { "vip", "new" },
            Address = new PostalAddress { City = "Amman", Street = "Rainbow" },
        };
    }

    private sealed class Customer
    {
        public string? Email { get; set; }

        public int Age { get; set; }

        public List<string> Tags { get; set; } = new List<string>();

        public PostalAddress? Address { get; set; }
    }

    private sealed class PostalAddress
    {
        public string? City { get; set; }

        public string? Street { get; set; }
    }

    private sealed class Order
    {
        public List<OrderLine> Lines { get; set; } = new List<OrderLine>();
    }

    private sealed class OrderLine
    {
        public string? Sku { get; set; }

        public int Quantity { get; set; }
    }

    private class Shape
    {
        public string? Name { get; set; }
    }

    private sealed class Circle : Shape
    {
        public int Radius { get; set; }
    }

    private sealed class Node
    {
        public string? Name { get; set; }

        public Node? Next { get; set; }
    }

    private sealed record Point(int X, int Y, List<string> Labels);

    private sealed class Counter
    {
        public int Count;

        public List<int> Values = new List<int>();
    }

    private sealed class Appointment
    {
        public DateOnly Day { get; set; }
    }

    private sealed class Account
    {
        public Account()
        {
        }

        public Account(string owner)
        {
            Owner = owner;
        }

        public string? Owner { get; private set; }

        public List<string> Roles { get; } = new List<string>();
    }
}
