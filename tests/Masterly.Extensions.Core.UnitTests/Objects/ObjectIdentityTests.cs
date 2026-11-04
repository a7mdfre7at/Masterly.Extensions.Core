using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

public sealed class ObjectIdentityTests
{
    private static readonly Regex LowerHex64 = new Regex("^[0-9a-f]{64}$", RegexOptions.None, TimeSpan.FromSeconds(1));

    [Fact]
    public void ToCanonicalJson_WhenPropertiesAreOutOfOrder_ShouldSortThemAtEveryDepth()
    {
        // Arrange
        object value = new
        {
            Zip = "11183",
            Address = new { Street = "Rainbow", City = "Amman" },
            Age = 40,
        };

        // Act
        string json = value.ToCanonicalJson();

        // Assert
        json.Should().Be("{\"Address\":{\"City\":\"Amman\",\"Street\":\"Rainbow\"},\"Age\":40,\"Zip\":\"11183\"}");
    }

    [Fact]
    public void ToCanonicalJson_WhenValueContainsArrays_ShouldKeepArrayOrderAndSortObjectsInside()
    {
        // Arrange
        object value = new
        {
            Items = new object[] { new { Qty = 2, Sku = "b" }, new { Qty = 1, Sku = "a" } },
            Tags = new[] { "z", "a" },
        };

        // Act
        string json = value.ToCanonicalJson();

        // Assert
        json.Should().Be("{\"Items\":[{\"Qty\":2,\"Sku\":\"b\"},{\"Qty\":1,\"Sku\":\"a\"}],\"Tags\":[\"z\",\"a\"]}");
    }

    [Fact]
    public void ToCanonicalJson_WhenValueIsADictionary_ShouldSortTheKeysOrdinally()
    {
        // Arrange
        Dictionary<string, int> value = new Dictionary<string, int> { ["b"] = 2, ["B"] = 1, ["a"] = 3 };

        // Act
        string json = value.ToCanonicalJson();

        // Assert
        json.Should().Be("{\"B\":1,\"a\":3,\"b\":2}");
    }

    [Fact]
    public void ToCanonicalJson_WhenValueIsNull_ShouldReturnTheNullLiteral()
    {
        // Arrange
        object? value = null;

        // Act
        string json = value.ToCanonicalJson();

        // Assert
        json.Should().Be("null");
    }

    [Fact]
    public void ToCanonicalJson_WhenValueIsAScalar_ShouldUseInvariantFormatting()
    {
        // Act
        string json = 1.5.ToCanonicalJson();

        // Assert
        json.Should().Be("1.5");
    }

    [Fact]
    public void ContentHash_WhenTwoTypesHaveTheSamePropertiesAndValues_ShouldHashEqual()
    {
        // Arrange
        Person person = new Person { Name = "Ahmad", Age = 40 };
        Contact contact = new Contact { Age = 40, Name = "Ahmad" };

        // Act
        string personHash = person.ContentHash();
        string contactHash = contact.ContentHash();

        // Assert
        personHash.Should().Be(contactHash);
        personHash.Should().MatchRegex(LowerHex64);
    }

    [Fact]
    public void ContentHash_WhenAnonymousPropertiesAreDeclaredInAnotherOrder_ShouldHashEqual()
    {
        // Arrange
        object first = new { Name = "Ahmad", Age = 40 };
        object second = new { Age = 40, Name = "Ahmad" };

        // Act & Assert
        first.ContentHash().Should().Be(second.ContentHash());
    }

    [Fact]
    public void ContentHash_WhenDictionaryImplementationsDiffer_ShouldHashEqual()
    {
        // Arrange
        Dictionary<string, int> hashed = new Dictionary<string, int> { ["b"] = 2, ["a"] = 1 };
        SortedDictionary<string, int> sorted = new SortedDictionary<string, int> { ["a"] = 1, ["b"] = 2 };

        // Act & Assert
        hashed.ContentHash().Should().Be(sorted.ContentHash());
    }

    [Fact]
    public void ContentHash_WhenAValueChanges_ShouldChangeTheHash()
    {
        // Arrange
        Customer before = new Customer { Name = "Ahmad", Age = 40 };
        Customer after = new Customer { Name = "Ahmad", Age = 41 };

        // Act & Assert
        before.ContentHash().Should().NotBe(after.ContentHash());
    }

    [Fact]
    public void ContentHash_WhenValueIsNull_ShouldHashTheNullLiteral()
    {
        // Arrange
        object? value = null;

        // Act
        string hash = value.ContentHash();

        // Assert
        hash.Should().Be("null".ToSha256().ToLowerInvariant());
        hash.Should().MatchRegex(LowerHex64);
    }

    [Fact]
    public void ApplyTo_WhenReplayingComparedChanges_ShouldMakeTheTargetMatch()
    {
        // Arrange
        Customer before = CreateCustomer();
        Customer after = CreateCustomer();
        after.Name = "Omar";
        after.Address!.City = "Irbid";
        after.Tags = new List<string> { "gold" };
        Customer target = CreateCustomer();

        // Act
        before.CompareProperties(after).ApplyTo(target);

        // Assert
        target.CompareProperties(after).Should().BeEmpty();
        target.Name.Should().Be("Omar");
        target.Address!.City.Should().Be("Irbid");
        target.Tags.Should().Equal("gold");
    }

    [Fact]
    public void ApplyTo_WhenChangeNeedsConversion_ShouldConvertToThePropertyType()
    {
        // Arrange
        Customer target = CreateCustomer();
        PropertyChange[] changes = { new PropertyChange("Age", 40, "42") };

        // Act
        changes.ApplyTo(target);

        // Assert
        target.Age.Should().Be(42);
    }

    [Fact]
    public void ApplyTo_WhenNoChanges_ShouldLeaveTheTargetUntouched()
    {
        // Arrange
        Customer target = CreateCustomer();
        Customer expected = CreateCustomer();

        // Act
        Array.Empty<PropertyChange>().ApplyTo(target);

        // Assert
        target.CompareProperties(expected).Should().BeEmpty();
    }

    [Fact]
    public void ApplyTo_WhenPathNamesAnUnknownProperty_ShouldThrowArgumentExceptionNamingThePath()
    {
        // Arrange
        Customer target = CreateCustomer();
        PropertyChange[] changes = { new PropertyChange("Address.Planet", null, "Mars") };

        // Act
        Action act = () => changes.ApplyTo(target);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("*Address.Planet*Planet*");
    }

    [Fact]
    public void ApplyTo_WhenAnIntermediateObjectIsNull_ShouldThrowArgumentExceptionNamingThePath()
    {
        // Arrange
        Customer target = CreateCustomer();
        target.Address = null;
        PropertyChange[] changes = { new PropertyChange("Address.City", "Amman", "Irbid") };

        // Act
        Action act = () => changes.ApplyTo(target);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("*Address.City*null*");
    }

    [Fact]
    public void ApplyTo_WhenPropertyIsReadOnly_ShouldThrowArgumentExceptionNamingThePath()
    {
        // Arrange
        Customer target = CreateCustomer();
        PropertyChange[] changes = { new PropertyChange("Id", 1, 2) };

        // Act
        Action act = () => changes.ApplyTo(target);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("*Id*read-only*");
    }

    [Fact]
    public void ApplyTo_WhenChangesContainNull_ShouldThrowArgumentException()
    {
        // Arrange
        Customer target = CreateCustomer();
        PropertyChange[] changes = { null! };

        // Act
        Action act = () => changes.ApplyTo(target);

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("changes");
    }

    [Fact]
    public void ApplyTo_WhenChangesIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<PropertyChange> changes = null!;

        // Act
        Action act = () => changes.ApplyTo(CreateCustomer());

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("changes");
    }

    [Fact]
    public void ApplyTo_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => Array.Empty<PropertyChange>().ApplyTo(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Address..City")]
    [InlineData("Address.")]
    public void ApplyTo_WhenPathHasAnEmptySegment_ShouldThrowArgumentExceptionNamingThePath(string path)
    {
        // Arrange
        Customer target = CreateCustomer();
        PropertyChange[] changes = { new PropertyChange(path, null, "Irbid") };

        // Act
        Action act = () => changes.ApplyTo(target);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage($"*'{path}'*not valid*");
    }

    [Fact]
    public void PropertyChangeToString_WhenAValueIsNeitherTextNorFormattableNorASequence_ShouldUseItsToString()
    {
        // Arrange
        PropertyChange change = new PropertyChange("Owner", new Tag("old"), new Tag("new"));

        // Act
        string result = change.ToString();

        // Assert
        result.Should().Be("Owner: <old> -> <new>");
    }

    private static Customer CreateCustomer()
    {
        return new Customer
        {
            Name = "Ahmad",
            Age = 40,
            Tags = new List<string> { "vip" },
            Address = new PostalAddress { City = "Amman", Street = "Rainbow" },
        };
    }

    private sealed class Customer
    {
        public int Id { get; } = 1;

        public string? Name { get; set; }

        public int Age { get; set; }

        public List<string> Tags { get; set; } = new List<string>();

        public PostalAddress? Address { get; set; }
    }

    private sealed class Person
    {
        public string? Name { get; set; }

        public int Age { get; set; }
    }

    private sealed class Contact
    {
        public int Age { get; set; }

        public string? Name { get; set; }
    }

    private sealed class PostalAddress
    {
        public string? City { get; set; }

        public string? Street { get; set; }
    }

    private sealed class Tag
    {
        private readonly string _name;

        public Tag(string name)
        {
            _name = name;
        }

        public override string ToString()
        {
            return $"<{_name}>";
        }
    }
}
