using System;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Types;

public sealed class GuidExtensionsTests
{
    private const string UrlSafeShortIdPattern = "^[A-Za-z0-9_-]{22}$";

    // Bytes FB EF BE encode to "++++" in Base64, and FF FF FF to "////", so these exercise both replacements.
    private static readonly Guid PlusHeavyGuid = new Guid(new byte[]
    {
        0xFB, 0xEF, 0xBE, 0xFB, 0xEF, 0xBE, 0xFB, 0xEF, 0xBE, 0xFB, 0xEF, 0xBE, 0xFB, 0xEF, 0xBE, 0xFB,
    });

    private static readonly Guid SlashHeavyGuid = new Guid(Enumerable.Repeat((byte)0xFF, 16).ToArray());

    [Fact]
    public void ToShortId_WhenCalled_ShouldReturn22UrlSafeCharacters()
    {
        // Act
        string result = Guid.NewGuid().ToShortId();

        // Assert
        result.Length.ShouldBe(22);
        result.ShouldMatch(UrlSafeShortIdPattern);
    }

    [Fact]
    public void ToShortId_WhenGuidIsEmpty_ShouldReturnAllAs()
    {
        // Act
        string result = Guid.Empty.ToShortId();

        // Assert
        result.ShouldBe("AAAAAAAAAAAAAAAAAAAAAA");
    }

    [Fact]
    public void ToShortId_WhenBase64WouldContainPlus_ShouldUseDashInstead()
    {
        // Act
        string result = PlusHeavyGuid.ToShortId();

        // Assert
        result.ShouldBe("---------------------w");
    }

    [Fact]
    public void ToShortId_WhenBase64WouldContainSlash_ShouldUseUnderscoreInstead()
    {
        // Act
        string result = SlashHeavyGuid.ToShortId();

        // Assert
        result.ShouldBe("_____________________w");
    }

    [Fact]
    public void ToShortId_WhenRoundTripped_ShouldReturnTheOriginalGuid()
    {
        // Arrange
        Guid original = Guid.NewGuid();

        // Act
        Guid result = original.ToShortId().FromShortId();

        // Assert
        result.ShouldBe(original);
    }

    [Fact]
    public void ToShortId_WhenRoundTrippingGuidsWithDashesAndUnderscores_ShouldReturnTheOriginalGuids()
    {
        // Act
        Guid[] result = { PlusHeavyGuid.ToShortId().FromShortId(), SlashHeavyGuid.ToShortId().FromShortId() };

        // Assert
        result.ShouldBe(new[] { PlusHeavyGuid, SlashHeavyGuid });
    }
}
