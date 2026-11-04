using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class ObjectExtensions
{
    /// <summary>
    /// Serializes the object to JSON with secrets masked, so it is safe to write to logs.
    /// Values of properties whose names look sensitive become <c>"***"</c>, at any depth:
    /// names containing password, secret, token, apikey, privatekey, authorization, cookie, creditcard,
    /// cardnumber or connectionstring, and names that are exactly pin, cvv, cvc, ssn, pwd or otp
    /// (case-insensitive, ignoring '_' and '-').
    /// </summary>
    /// <example>
    /// <c>logger.LogInformation("Login {User}", user.ToSafeJson());</c> →
    /// <c>{"Name":"Ahmad","Password":"***","ApiToken":"***"}</c>
    /// </example>
    /// <param name="obj">The object. <c>null</c> gives <c>"null"</c>.</param>
    /// <param name="additionalSensitiveNames">More property names to mask (exact match, same normalization),
    /// such as "Salary" or "NationalId".</param>
    /// <returns>The masked JSON.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="additionalSensitiveNames"/> is <c>null</c>.</exception>
    /// <exception cref="JsonException">The object graph contains a cycle.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static string ToSafeJson(this object? obj, params string[] additionalSensitiveNames)
    {
        Check.NotNull(additionalSensitiveNames);

        return SensitiveDataMasker.Serialize(obj, additionalSensitiveNames);
    }
}
