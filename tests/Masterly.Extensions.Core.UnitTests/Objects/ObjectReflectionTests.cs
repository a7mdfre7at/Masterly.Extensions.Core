using System;
using System.Reflection;
using Shouldly;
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
        result.ShouldBe("Ahmad");
    }

    [Fact]
    public void GetPropertyValue_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue("Missing");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("propertyName");
    }

    [Fact]
    public void GetPropertyValue_WhenNameCaseDiffers_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue("owner");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("propertyName");
    }

    [Fact]
    public void GetPropertyValue_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = null!;

        // Act
        Action act = () => account.GetPropertyValue("Owner");

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("target");
    }

    [Fact]
    public void GetPropertyValue_WhenPropertyNameIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("propertyName");
    }

    [Fact]
    public void GetPropertyValueOfT_WhenTypeMatches_ShouldReturnTypedValue()
    {
        // Arrange
        Account account = new Account { Balance = 100 };

        // Act
        int result = account.GetPropertyValue<int>("Balance");

        // Assert
        result.ShouldBe(100);
    }

    [Fact]
    public void GetPropertyValueOfT_WhenTypeDiffers_ShouldThrowInvalidCastException()
    {
        // Arrange
        Account account = new Account { Owner = "Ahmad" };

        // Act
        Action act = () => account.GetPropertyValue<int>("Owner");

        // Assert
        Should.Throw<InvalidCastException>(act);
    }

    [Fact]
    public void GetPropertyValueOfT_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.GetPropertyValue<int>("Missing");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("propertyName");
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyIsWritable_ShouldSetValue()
    {
        // Arrange
        Account account = new Account();

        // Act
        account.SetPropertyValue(250, "Balance");

        // Assert
        account.Balance.ShouldBe(250);
    }

    [Fact]
    public void SetPropertyValue_WhenValueIsNull_ShouldSetNull()
    {
        // Arrange
        Account account = new Account { Owner = "Ahmad" };

        // Act
        account.SetPropertyValue(null, "Owner");

        // Assert
        account.Owner.ShouldBeNull();
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.SetPropertyValue(1, "Missing");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("propertyName");
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyIsReadOnly_ShouldThrowArgumentException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.SetPropertyValue("X", "Code");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("propertyName");
    }

    [Fact]
    public void SetPropertyValue_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = null!;

        // Act
        Action act = () => account.SetPropertyValue(1, "Balance");

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("target");
    }

    [Fact]
    public void SetPropertyValue_WhenPropertyNameIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Account account = new Account();

        // Act
        Action act = () => account.SetPropertyValue(1, null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("propertyName");
    }
}
