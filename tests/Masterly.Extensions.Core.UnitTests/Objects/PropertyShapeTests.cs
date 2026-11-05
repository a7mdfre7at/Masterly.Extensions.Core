using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

// Write-only properties and runtime types that differ from the static type, across the reflection-based helpers.
public sealed class PropertyShapeTests
{
    private static readonly Login[] Logins = { new Login { Name = "Ann", Age = 30, Password = "s3cret" } };

    [Fact]
    public void ToCsv_WhenATypeHasAWriteOnlyProperty_ShouldLeaveItOut()
    {
        // Act
        string result = Logins.ToCsv();

        // Assert
        result.ShouldBe("Name,Age\r\nAnn,30\r\n");
    }

    [Fact]
    public void ToHtmlTable_WhenATypeHasAWriteOnlyProperty_ShouldLeaveItOut()
    {
        // Act
        string result = Logins.ToHtmlTable();

        // Assert
        result.ShouldBe(
            "<table><thead><tr><th>Name</th><th>Age</th></tr></thead>"
            + "<tbody><tr><td>Ann</td><td>30</td></tr></tbody></table>");
    }

    [Fact]
    public void ToTable_WhenATypeHasAWriteOnlyProperty_ShouldLeaveItOut()
    {
        // Arrange
        using CultureScope culture = new CultureScope(string.Empty);

        // Act
        string result = Logins.ToTable();

        // Assert
        result.ShouldBe(string.Join(
            Environment.NewLine,
            "┌──────┬─────┐",
            "│ Name │ Age │",
            "├──────┼─────┤",
            "│ Ann  │  30 │",
            "└──────┴─────┘"));
    }

    [Fact]
    public void AsDictionary_WhenATypeHasAWriteOnlyProperty_ShouldLeaveItOut()
    {
        // Act
        IDictionary<string, object?> result = Logins[0].AsDictionary();

        // Assert
        result.Keys.ShouldBe(new[] { "Name", "Age" }, ignoreOrder: true);
    }

    [Fact]
    public void CompareProperties_WhenRuntimeTypesDiffer_ShouldCompareOnlyTheDeclaredTypesProperties()
    {
        // Arrange
        Pet before = new Dog { Name = "Rex", Barks = true };
        Pet after = new Cat { Name = "Tom", Purrs = true };

        // Act
        IReadOnlyList<PropertyChange> changes = before.CompareProperties(after);

        // Assert
        changes.Select(change => change.ToString()).ShouldBe(new[] { "Name: \"Rex\" -> \"Tom\"" });
    }

    public sealed class Login
    {
        private string _password = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }

        public string Password
        {
            set => _password = value;
        }

        public bool Accepts(string password)
        {
            return _password == password;
        }
    }

    public class Pet
    {
        public string Name { get; set; } = string.Empty;
    }

    public sealed class Dog : Pet
    {
        public bool Barks { get; set; }
    }

    public sealed class Cat : Pet
    {
        public bool Purrs { get; set; }
    }
}
