using System;
using System.Globalization;

namespace Masterly.Extensions.Core.UnitTests;

/// <summary>
/// Switches <see cref="CultureInfo.CurrentCulture"/> for the lifetime of the scope and restores it on dispose.
/// </summary>
internal sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _originalCulture;

    public CultureScope(string cultureName)
    {
        _originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(cultureName);
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _originalCulture;
    }
}
