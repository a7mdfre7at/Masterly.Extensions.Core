using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Serializes an object to JSON and replaces the values of sensitive-looking properties with "***".
/// Names are compared case-insensitively, ignoring '_' and '-'.
/// </summary>
internal static class SensitiveDataMasker
{
    private const string Mask = "***";

    // Masked when the property name contains one of these: "UserPassword", "api_key", "RefreshToken", ...
    private static readonly string[] SensitiveFragments =
    {
        "password", "passwd", "secret", "token", "apikey", "privatekey", "authorization", "cookie",
        "creditcard", "cardnumber", "connectionstring",
    };

    // Masked only on an exact match, because they are short enough to appear inside harmless names ("shipping").
    private static readonly HashSet<string> SensitiveExactNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "pin", "cvv", "cvc", "ssn", "pwd", "otp",
    };

    [RequiresUnreferencedCode(TrimWarnings.Json)]
    [RequiresDynamicCode(TrimWarnings.Json)]
    public static string Serialize(object? value, IEnumerable<string> additionalNames)
    {
        if (value is null)
        {
            return "null";
        }

        HashSet<string> extraNames = new HashSet<string>(additionalNames.Select(Normalize), StringComparer.Ordinal);
        JsonNode? root = JsonSerializer.SerializeToNode(value, value.GetType());
        MaskNode(root, extraNames);

        return root?.ToJsonString() ?? "null";
    }

    private static void MaskNode(JsonNode? node, HashSet<string> extraNames)
    {
        if (node is JsonArray array)
        {
            foreach (JsonNode? item in array)
            {
                MaskNode(item, extraNames);
            }

            return;
        }

        if (node is not JsonObject jsonObject)
        {
            return;
        }

        foreach (string name in jsonObject.Select(property => property.Key).ToList())
        {
            if (jsonObject[name] is not null && IsSensitive(name, extraNames))
            {
                jsonObject[name] = Mask;
            }
            else
            {
                MaskNode(jsonObject[name], extraNames);
            }
        }
    }

    private static bool IsSensitive(string name, HashSet<string> extraNames)
    {
        string normalized = Normalize(name);

        return SensitiveExactNames.Contains(normalized)
            || extraNames.Contains(normalized)
            || SensitiveFragments.Any(fragment => normalized.Contains(fragment));
    }

    private static string Normalize(string name)
    {
        return name.Replace("_", string.Empty).Replace("-", string.Empty).ToLowerInvariant();
    }
}
