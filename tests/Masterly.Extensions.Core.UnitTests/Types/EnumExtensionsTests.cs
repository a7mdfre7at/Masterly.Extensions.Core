using System;
using System.Collections.Generic;
using System.ComponentModel;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

internal enum OrderStatus
{
    [Description("Waiting for payment")]
    Pending,

    Shipped,
}

[Flags]
internal enum Permissions
{
    None = 0,

    [Description("Can read")]
    Read = 1,

    Write = 2,

    [Description("Can execute")]
    Execute = 4,

    [Description("Read and write")]
    ReadWrite = Read | Write,
}

[Flags]
internal enum SignedFlags
{
    Negative = -2,
    One = 1,
    Two = 2,
}

[Flags]
internal enum WideFlags : ulong
{
    Low = 1,
    High = 1UL << 63,
}

public sealed class EnumExtensionsTests
{
    [Fact]
    public void GetDescription_WhenMemberHasDescriptionAttribute_ShouldReturnDescription()
    {
        // Act
        string result = OrderStatus.Pending.GetDescription();

        // Assert
        result.ShouldBe("Waiting for payment");
    }

    [Fact]
    public void GetDescription_WhenMemberHasNoDescriptionAttribute_ShouldReturnMemberName()
    {
        // Act
        string result = OrderStatus.Shipped.GetDescription();

        // Assert
        result.ShouldBe("Shipped");
    }

    [Fact]
    public void GetDescription_WhenValueIsUnnamedFlagCombination_ShouldJoinMemberDescriptions()
    {
        // Arrange
        Permissions value = Permissions.Read | Permissions.Write | Permissions.Execute;

        // Act
        string result = value.GetDescription();

        // Assert
        result.ShouldBe("Can read, Write, Can execute");
    }

    [Fact]
    public void GetDescription_WhenCombinationHasItsOwnNamedMember_ShouldReturnThatMembersDescription()
    {
        // Arrange
        Permissions value = Permissions.Read | Permissions.Write;

        // Act
        string result = value.GetDescription();

        // Assert
        result.ShouldBe("Read and write");
    }

    [Fact]
    public void GetDescription_WhenFlagsValueHasNoDefinedBits_ShouldReturnNumericText()
    {
        // Arrange
        Permissions value = (Permissions)8;

        // Act
        string result = value.GetDescription();

        // Assert
        result.ShouldBe("8");
    }

    [Fact]
    public void GetDescription_WhenNonFlagsValueIsUndefined_ShouldReturnNumericText()
    {
        // Arrange
        OrderStatus value = (OrderStatus)99;

        // Act
        string result = value.GetDescription();

        // Assert
        result.ShouldBe("99");
    }

    [Fact]
    public void GetDescription_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Enum value = null!;

        // Act
        Action act = () => value.GetDescription();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("value");
    }

    [Fact]
    public void GetFlags_WhenValueCombinesFlags_ShouldReturnSingleBitMembersInDeclarationOrder()
    {
        // Arrange
        Permissions value = Permissions.Execute | Permissions.Read;

        // Act
        IReadOnlyList<Permissions> result = value.GetFlags();

        // Assert
        result.ShouldBe(new[] { Permissions.Read, Permissions.Execute });
    }

    [Fact]
    public void GetFlags_WhenValueIsNamedCombination_ShouldReturnOnlySingleBitMembers()
    {
        // Act
        IReadOnlyList<Permissions> result = Permissions.ReadWrite.GetFlags();

        // Assert
        result.ShouldBe(new[] { Permissions.Read, Permissions.Write });
    }

    [Fact]
    public void GetFlags_WhenValueIsZero_ShouldReturnEmpty()
    {
        // Act
        IReadOnlyList<Permissions> result = Permissions.None.GetFlags();

        // Assert
        result.ShouldBeEmpty();
    }

    [Fact]
    public void GetFlags_WhenEnumHasNegativeMember_ShouldNotThrowAndReturnSetFlags()
    {
        // Arrange
        SignedFlags value = SignedFlags.One | SignedFlags.Two;

        // Act
        IReadOnlyList<SignedFlags> result = value.GetFlags();

        // Assert
        result.ShouldBe(new[] { SignedFlags.One, SignedFlags.Two });
    }

    [Fact]
    public void GetFlags_WhenValueIsNegativeMember_ShouldNotThrow()
    {
        // Act
        Func<IReadOnlyList<SignedFlags>> act = () => SignedFlags.Negative.GetFlags();

        // Assert
        Should.NotThrow(act);
    }

    [Fact]
    public void GetFlags_WhenEnumIsUnsignedLongWithHighBit_ShouldIncludeHighBitMember()
    {
        // Arrange
        WideFlags value = WideFlags.Low | WideFlags.High;

        // Act
        IReadOnlyList<WideFlags> result = value.GetFlags();

        // Assert
        result.ShouldBe(new[] { WideFlags.Low, WideFlags.High });
    }
}
