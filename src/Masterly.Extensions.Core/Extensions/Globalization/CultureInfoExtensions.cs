using Masterly.Extensions.Core.Internal;

namespace System.Globalization;

/// <summary>
/// Extension methods for <see cref="CultureInfo"/>.
/// </summary>
public static class CultureInfoExtensions
{
    /// <summary>
    /// Makes this culture the current culture and UI culture until the returned handle is disposed,
    /// then restores the previous ones. Handy for formatting in a specific language, and for tests.
    /// </summary>
    /// <example>
    /// <code>
    /// using (CultureInfo.GetCultureInfo("ar-JO").Use())
    /// {
    ///     string text = price.ToString("C");   // formatted for Jordan
    /// }
    /// </code>
    /// </example>
    /// <param name="culture">The culture to switch to.</param>
    /// <returns>A handle that restores the previous cultures when disposed. Disposing twice restores once.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="culture"/> is <c>null</c>.</exception>
    public static IDisposable Use(this CultureInfo culture)
    {
        Check.NotNull(culture);

        CultureScope scope = new CultureScope(CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        return scope;
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _previousCulture;
        private readonly CultureInfo _previousUiCulture;
        private bool _disposed;

        public CultureScope(CultureInfo previousCulture, CultureInfo previousUiCulture)
        {
            _previousCulture = previousCulture;
            _previousUiCulture = previousUiCulture;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CultureInfo.CurrentCulture = _previousCulture;
            CultureInfo.CurrentUICulture = _previousUiCulture;
        }
    }
}
