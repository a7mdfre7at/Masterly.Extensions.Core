using System;
using System.Reflection;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

internal sealed class Account
{
    public string? Owner { get; set; }

    public int Balance { get; set; }

    public string Code => "ACC";
}

public sealed class ObjectReflectionTests
{
    [Fact]
    public void GetPropertyValue_WhenPropertyExists_ShouldReturnValue()
    {
        // Arrange
        Account account = new Account { Owner = "Ahmad" };

        // Act
        object? result = account.GetPropertyValue("Owner");

        // Assert
        result.Should().Be("Ahmad");
    }

    [Fact]
    public void GetPropertyValue_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue("Missing");

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("propertyName");
    }

    [Fact]
    public void GetPropertyValue_WhenNameCaseDiffers_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue("owner");

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("propertyName");
    }

    [Fact]
    public void GetPropertyValue_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = null!;

        // Act
        Action act = () => account.GetPropertyValue("Owner");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void GetPropertyValue_WhenPropertyNameIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("propertyName");
    }

    [Fact]
    public void GetPropertyValueOfT_WhenTypeMatches_ShouldReturnTypedValue()
    {
        // Arrange
        Account account = new Account { Balance = 100 };

        // Act
        int result = account.GetPropertyValue<int>("Balance");

        // Assert
        result.Should().Be(100);
    }

    [Fact]
    public void GetPropertyValueOfT_WhenTypeDiffers_ShouldThrowInvalidCastException()
    {
        // Arrange
        Account account = new Account { Owner = "Ahmad" };

        // Act
        Action act = () => account.GetPropertyValue<int>("Owner");

        // Assert
        act.Should().Throw<InvalidCastException>();
    }

    [Fact]
    public void GetPropertyValueOfT_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue<int>("Missing");

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("propertyName");
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyIsWritable_ShouldSetValue()
    {
        // Arrange
        Account account = new Account();

        // Act
        account.SetPropertyValue(250, "Balance");

        // Assert
        account.Balance.Should().Be(250);
    }

    [Fact]
    public void SetPropertyValue_WhenValueIsNull_ShouldSetNull()
    {
        // Arrange
        Account account = new Account { Owner = "Ahmad" };

        // Act
        account.SetPropertyValue(null, "Owner");

        // Assert
        account.Owner.Should().BeNull();
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.SetPropertyValue(1, "Missing");

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("propertyName");
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyIsReadOnly_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.SetPropertyValue("X", "Code");

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("propertyName");
    }

    [Fact]
    public void SetPropertyValue_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = null!;

        // Act
        Action act = () => account.SetPropertyValue(1, "Balance");

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyNameIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.SetPropertyValue(1, null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("propertyName");
    }
}
