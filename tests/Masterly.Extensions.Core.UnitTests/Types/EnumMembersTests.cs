using System;
using System.ComponentModel;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

public sealed class EnumMembersTests
{
    [Fact]
    public void GetAttribute_WhenMemberHasAttribute_ShouldReturnIt()
    {
        // Act
        DescriptionAttribute? result = OrderStatus.Pending.GetAttribute<DescriptionAttribute>();

        // Assert
        result.Should().NotBeNull();
        result!.Description.Should().Be("Waiting for payment");
    }

    [Fact]
    public void GetAttribute_WhenMemberHasNoSuchAttribute_ShouldReturnNull()
    {
        // Act
        DescriptionAttribute? result = OrderStatus.Shipped.GetAttribute<DescriptionAttribute>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetAttribute_WhenValueIsNotDefined_ShouldReturnNull()
    {
        // Act
        DescriptionAttribute? result = ((OrderStatus)42).GetAttribute<DescriptionAttribute>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetAttribute_WhenValueIsUnnamedFlagCombination_ShouldReturnNull()
    {
        // Arrange
        Permissions value = Permissions.Read | Permissions.Execute;

        // Act
        DescriptionAttribute? result = value.GetAttribute<DescriptionAttribute>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetAttribute_WhenFlagCombinationIsDeclared_ShouldReturnItsAttribute()
    {
        // Act
        DescriptionAttribute? result = Permissions.ReadWrite.GetAttribute<DescriptionAttribute>();

        // Assert
        result!.Description.Should().Be("Read and write");
    }

    [Fact]
    public void GetAttribute_WhenValueIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Enum value = null!;

        // Act
        Action act = () => value.GetAttribute<DescriptionAttribute>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("value");
    }

    [Theory]
    [InlineData((int)OrderStatus.Pending, true)]
    [InlineData((int)OrderStatus.Shipped, true)]
    [InlineData(3, false)]
    [InlineData(42, false)]
    public void IsDefined_WhenEnumHasNoFlags_ShouldAcceptDeclaredMembersOnly(int rawValue, bool expected)
    {
        // Arrange
        OrderStatus value = (OrderStatus)rawValue;

        // Act
        bool result = value.IsDefined();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData((int)Permissions.None, true)]
    [InlineData((int)Permissions.Read, true)]
    [InlineData((int)Permissions.ReadWrite, true)]
    [InlineData((int)(Permissions.Read | Permissions.Execute), true)]
    [InlineData((int)(Permissions.Read | Permissions.Write | Permissions.Execute), true)]
    [InlineData(8, false)]
    [InlineData((int)Permissions.Read | 8, false)]
    public void IsDefined_WhenEnumHasFlags_ShouldAcceptCombinationsOfDeclaredBits(int rawValue, bool expected)
    {
        // Arrange
        Permissions value = (Permissions)rawValue;

        // Act
        bool result = value.IsDefined();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsDefined_WhenZeroIsNotDeclared_ShouldReturnFalse()
    {
        // Act
        bool result = ((SignedFlags)0).IsDefined();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsDefined_WhenHighBitOfUnsignedLongIsSet_ShouldReturnTrue()
    {
        // Act
        bool result = (WideFlags.Low | WideFlags.High).IsDefined();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void WithFlag_ShouldSetTheBit()
    {
        // Act
        Permissions result = Permissions.Read.WithFlag(Permissions.Write);

        // Assert
        result.Should().Be(Permissions.ReadWrite);
    }

    [Fact]
    public void WithFlag_WhenBitAlreadySet_ShouldReturnSameValue()
    {
        // Act
        Permissions result = Permissions.ReadWrite.WithFlag(Permissions.Read);

        // Assert
        result.Should().Be(Permissions.ReadWrite);
    }

    [Fact]
    public void WithFlag_WhenUnderlyingTypeIsSignedWithNegativeMember_ShouldKeepTheSign()
    {
        // Act
        SignedFlags result = SignedFlags.One.WithFlag(SignedFlags.Negative);

        // Assert
        result.Should().Be((SignedFlags)(-1));
    }

    [Fact]
    public void WithFlag_WhenUnderlyingTypeIsUnsignedLong_ShouldSetTheHighBit()
    {
        // Act
        WideFlags result = WideFlags.Low.WithFlag(WideFlags.High);

        // Assert
        result.Should().Be(WideFlags.Low | WideFlags.High);
    }

    [Fact]
    public void WithoutFlag_ShouldClearTheBit()
    {
        // Act
        Permissions result = Permissions.ReadWrite.WithoutFlag(Permissions.Write);

        // Assert
        result.Should().Be(Permissions.Read);
    }

    [Fact]
    public void WithoutFlag_WhenBitIsNotSet_ShouldReturnSameValue()
    {
        // Act
        Permissions result = Permissions.Read.WithoutFlag(Permissions.Execute);

        // Assert
        result.Should().Be(Permissions.Read);
    }

    [Fact]
    public void WithoutFlag_WhenUnderlyingTypeIsSignedWithNegativeMember_ShouldClearOnlyThatBit()
    {
        // Arrange
        SignedFlags value = (SignedFlags)(-1);

        // Act
        SignedFlags result = value.WithoutFlag(SignedFlags.One);

        // Assert
        result.Should().Be(SignedFlags.Negative);
    }

    [Theory]
    [InlineData((int)Permissions.Read, (int)Permissions.ReadWrite, true)]
    [InlineData((int)Permissions.ReadWrite, (int)(Permissions.Write | Permissions.Execute), true)]
    [InlineData((int)Permissions.Execute, (int)Permissions.ReadWrite, false)]
    [InlineData((int)Permissions.Read, (int)Permissions.None, false)]
    [InlineData((int)Permissions.None, (int)Permissions.None, false)]
    public void HasAnyFlag_ShouldReturnTrueWhenAnyBitIsShared(int rawValue, int rawFlags, bool expected)
    {
        // Arrange
        Permissions value = (Permissions)rawValue;
        Permissions flags = (Permissions)rawFlags;

        // Act
        bool result = value.HasAnyFlag(flags);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void HasAnyFlag_WhenUnderlyingTypeIsUnsignedLong_ShouldSeeTheHighBit()
    {
        // Act
        bool result = (WideFlags.Low | WideFlags.High).HasAnyFlag(WideFlags.High);

        // Assert
        result.Should().BeTrue();
    }
}
