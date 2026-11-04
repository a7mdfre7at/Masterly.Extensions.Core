using System;
using System.Collections.Generic;
using System.Reflection;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

[AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = true)]
internal sealed class TagAttribute : Attribute
{
    public TagAttribute(string name)
    {
        Name = name;
    }

    public string Name { get; }
}

[AttributeUsage(AttributeTargets.All, Inherited = true)]
internal sealed class MarkerAttribute : Attribute
{
}

[Marker]
internal class AnnotatedBase
{
    [Tag("first")]
    [Tag("second")]
    public int Tagged { get; set; }

    public int Plain { get; set; }

    [Marker]
    public virtual void Run()
    {
    }
}

internal sealed class AnnotatedDerived : AnnotatedBase
{
    public override void Run()
    {
    }
}

public sealed class MemberInfoExtensionsTests
{
    private static readonly PropertyInfo TaggedProperty =
        typeof(AnnotatedBase).GetProperty(nameof(AnnotatedBase.Tagged))!;

    private static readonly PropertyInfo PlainProperty =
        typeof(AnnotatedBase).GetProperty(nameof(AnnotatedBase.Plain))!;

    private static readonly MethodInfo RunMethod =
        typeof(AnnotatedBase).GetMethod(nameof(AnnotatedBase.Run))!;

    [Fact]
    public void GetAttribute_WhenTypeHasAttribute_ShouldReturnIt()
    {
        // Act
        MarkerAttribute? result = typeof(AnnotatedBase).GetAttribute<MarkerAttribute>();

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void GetAttribute_WhenAttributeIsOnBaseType_ShouldFindItThroughInheritance()
    {
        // Act
        MarkerAttribute? result = typeof(AnnotatedDerived).GetAttribute<MarkerAttribute>();

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void GetAttribute_WhenInheritIsFalseAndAttributeIsOnBaseType_ShouldReturnNull()
    {
        // Act
        MarkerAttribute? result = typeof(AnnotatedDerived).GetAttribute<MarkerAttribute>(inherit: false);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetAttribute_WhenMethodOverrideInheritsAttribute_ShouldReturnIt()
    {
        // Arrange
        MethodInfo overriddenRun = typeof(AnnotatedDerived).GetMethod(nameof(AnnotatedDerived.Run))!;

        // Act
        MarkerAttribute? result = overriddenRun.GetAttribute<MarkerAttribute>();

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void GetAttribute_WhenMemberHasNoSuchAttribute_ShouldReturnNull()
    {
        // Act
        TagAttribute? result = PlainProperty.GetAttribute<TagAttribute>();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetAttribute_WhenAttributeIsAppliedTwice_ShouldThrowAmbiguousMatchException()
    {
        // Act
        Action act = () => TaggedProperty.GetAttribute<TagAttribute>();

        // Assert
        act.Should().Throw<AmbiguousMatchException>();
    }

    [Fact]
    public void GetAttribute_WhenMemberIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        MemberInfo member = null!;

        // Act
        Action act = () => member.GetAttribute<MarkerAttribute>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("member");
    }

    [Fact]
    public void GetAttributes_WhenAttributeIsAppliedTwice_ShouldReturnBothInDeclarationOrder()
    {
        // Act
        IReadOnlyList<TagAttribute> result = TaggedProperty.GetAttributes<TagAttribute>();

        // Assert
        result.Should().HaveCount(2);
        result[0].Name.Should().Be("first");
        result[1].Name.Should().Be("second");
    }

    [Fact]
    public void GetAttributes_WhenMemberHasNone_ShouldReturnEmptyList()
    {
        // Act
        IReadOnlyList<TagAttribute> result = RunMethod.GetAttributes<TagAttribute>();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetAttributes_WhenMemberIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        MemberInfo member = null!;

        // Act
        Action act = () => member.GetAttributes<TagAttribute>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("member");
    }

    [Fact]
    public void HasAttribute_WhenMethodHasAttribute_ShouldReturnTrue()
    {
        // Act
        bool result = RunMethod.HasAttribute<MarkerAttribute>();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void HasAttribute_WhenMemberLacksAttribute_ShouldReturnFalse()
    {
        // Act
        bool result = TaggedProperty.HasAttribute<MarkerAttribute>();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void HasAttribute_WhenAttributeIsOnBaseType_ShouldReturnTrue()
    {
        // Act
        bool result = typeof(AnnotatedDerived).HasAttribute<MarkerAttribute>();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void HasAttribute_WhenMemberIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        MemberInfo member = null!;

        // Act
        Action act = () => member.HasAttribute<MarkerAttribute>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("member");
    }
}
