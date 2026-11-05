using System;
using System.Globalization;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Globalization;

public sealed class CultureInfoExtensionsTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    [Fact]
    public void Use_WhenCalled_ShouldSwitchCurrentCultureAndUiCulture()
    {
        // Arrange
        using CultureScope restore = new CultureScope("en-US");

        // Act
        using IDisposable handle = German.Use();

        // Assert
        CultureInfo.CurrentCulture.ShouldBe(German);
        CultureInfo.CurrentUICulture.ShouldBe(German);
    }

    [Fact]
    public void Use_WhenHandleIsDisposed_ShouldRestoreBothPreviousCultures()
    {
        // Arrange
        using CultureScope restore = new CultureScope("en-US");
        CultureInfo.CurrentUICulture = French;
        IDisposable handle = German.Use();

        // Act
        handle.Dispose();

        // Assert
        CultureInfo.CurrentCulture.ShouldBe(English);
        CultureInfo.CurrentUICulture.ShouldBe(French);
    }

    [Fact]
    public void Use_WhenHandleIsDisposedTwice_ShouldRestoreOnlyOnce()
    {
        // Arrange
        using CultureScope restore = new CultureScope("en-US");
        CultureInfo.CurrentUICulture = English;
        IDisposable germanHandle = German.Use();
        germanHandle.Dispose();
        using IDisposable frenchHandle = French.Use();

        // Act
        germanHandle.Dispose();

        // Assert
        CultureInfo.CurrentCulture.ShouldBe(French);
        CultureInfo.CurrentUICulture.ShouldBe(French);
    }

    [Fact]
    public void Use_WhenNested_ShouldRestoreEachLevelInOrder()
    {
        // Arrange
        using CultureScope restore = new CultureScope("en-US");
        CultureInfo.CurrentUICulture = English;
        IDisposable outer = German.Use();
        IDisposable inner = French.Use();

        // Act
        inner.Dispose();
        CultureInfo afterInner = CultureInfo.CurrentCulture;
        outer.Dispose();

        // Assert
        afterInner.ShouldBe(German);
        CultureInfo.CurrentCulture.ShouldBe(English);
        CultureInfo.CurrentUICulture.ShouldBe(English);
    }

    [Fact]
    public void Use_WhenFormattingInsideTheScope_ShouldUseTheCulture()
    {
        // Arrange
        using CultureScope restore = new CultureScope("en-US");
        using IDisposable handle = German.Use();

        // Act
        string text = 1234.5.ToString("N1");

        // Assert
        text.ShouldBe("1.234,5");
    }

    [Fact]
    public void Use_WhenCultureIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        CultureInfo culture = null!;

        // Act
        Action act = () => culture.Use();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("culture");
    }
}
