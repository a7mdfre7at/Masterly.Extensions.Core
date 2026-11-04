using System;
using System.Globalization;

namespace Masterly.Extensions.Core.UnitTests;

/// <summary>
/// Switches <see cref="CultureInfo.CurrentCulture"/> for the lifetime of the scope and restores it on dispose.
/// <see cref="CultureInfo.CurrentUICulture"/> is not switched, but is restored too, so tests that change it
/// cannot leak it into other tests.
/// </summary>
internal sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _originalCulture;
    private readonly CultureInfo _originalUiCulture;

    public CultureScope(string cultureName)
    {
        _originalCulture = CultureInfo.CurrentCulture;
        _originalUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = new CultureInfo(cultureName);
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _originalCulture;
        CultureInfo.CurrentUICulture = _originalUiCulture;
    }
}
