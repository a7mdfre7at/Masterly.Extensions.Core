using Masterly.Extensions.Core.Internal;

namespace System;

/// <remarks>
/// <c>Once</c>, <c>Negate</c> and <c>Compose</c> build new delegates from existing ones. As with
/// <c>Memoize</c>, assign a lambda or method name to a delegate variable before calling them.
/// </remarks>
public static partial class FunctionExtensions
{
    /// <summary>
    /// Wraps the action so it runs only once; later calls do nothing. Thread-safe: calls that arrive while the
    /// first run is in progress wait for it. A run that throws does not count, so the next call tries again.
    /// </summary>
    /// <example>
    /// <code>
    /// Action initialize = InitializeNativeLibrary;
    /// Action ensureInitialized = initialize.Once();   // safe to call from every entry point
    /// </code>
    /// </example>
    /// <param name="action">The action to run once.</param>
    /// <returns>The run-once action.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <c>null</c>.</exception>
    public static Action Once(this Action action)
    {
        Check.NotNull(action);

        MemoCell<bool> run = new MemoCell<bool>(() =>
        {
            action();
            return true;
        });

        return () => _ = run.Value;
    }

    /// <summary>
    /// Wraps the function so it runs only once and every later call returns the cached result. Thread-safe:
    /// concurrent first calls share one run. A run that throws is not cached, so the next call tries again.
    /// </summary>
    /// <example>
    /// <code>
    /// Func&lt;Settings&gt; load = LoadSettings;
    /// Func&lt;Settings&gt; settings = load.Once();   // settings() reads the file at most once
    /// </code>
    /// </example>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="function">The function to run once.</param>
    /// <returns>The run-once function.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="function"/> is <c>null</c>.</exception>
    public static Func<T> Once<T>(this Func<T> function)
    {
        Check.NotNull(function);

        MemoCell<T> result = new MemoCell<T>(function);

        return () => result.Value;
    }

    /// <summary>
    /// Returns the opposite predicate: <c>items.Where(isValid.Negate())</c> keeps the invalid items.
    /// </summary>
    /// <typeparam name="T">The argument type.</typeparam>
    /// <param name="predicate">The predicate to invert.</param>
    /// <returns>A predicate that is <c>true</c> exactly when <paramref name="predicate"/> is <c>false</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="predicate"/> is <c>null</c>.</exception>
    public static Func<T, bool> Negate<T>(this Func<T, bool> predicate)
    {
        Check.NotNull(predicate);

        return value => !predicate(value);
    }

    /// <summary>
    /// Chains two functions into one that applies <paramref name="first"/> and then <paramref name="second"/>:
    /// <c>parse.Compose(validate)</c> is <c>input => validate(parse(input))</c>.
    /// </summary>
    /// <typeparam name="T">The argument type.</typeparam>
    /// <typeparam name="TIntermediate">What <paramref name="first"/> returns and
    /// <paramref name="second"/> takes.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="first">The function applied first.</param>
    /// <param name="second">The function applied to the result of <paramref name="first"/>.</param>
    /// <returns>The combined function.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="first"/> or <paramref name="second"/> is
    /// <c>null</c>.</exception>
    public static Func<T, TResult> Compose<T, TIntermediate, TResult>(
        this Func<T, TIntermediate> first,
        Func<TIntermediate, TResult> second)
    {
        Check.NotNull(first);
        Check.NotNull(second);

        return value => second(first(value));
    }
}
