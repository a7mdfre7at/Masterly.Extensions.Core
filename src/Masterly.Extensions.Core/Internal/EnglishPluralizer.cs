using System;
using System.Collections.Generic;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// English plural rules: a list of irregular and uncountable words, then the regular suffix rules.
/// Only the last word of a phrase is changed ("credit card" → "credit cards").
/// </summary>
internal static class EnglishPluralizer
{
    private static readonly Dictionary<string, string> IrregularPlurals =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["person"] = "people", ["man"] = "men", ["woman"] = "women", ["child"] = "children",
            ["tooth"] = "teeth", ["foot"] = "feet", ["mouse"] = "mice", ["goose"] = "geese", ["ox"] = "oxen",
            ["leaf"] = "leaves", ["knife"] = "knives", ["life"] = "lives", ["wife"] = "wives",
            ["half"] = "halves", ["wolf"] = "wolves", ["shelf"] = "shelves", ["loaf"] = "loaves",
            ["calf"] = "calves", ["thief"] = "thieves", ["hero"] = "heroes", ["potato"] = "potatoes",
            ["tomato"] = "tomatoes", ["echo"] = "echoes", ["cactus"] = "cacti", ["analysis"] = "analyses",
            ["crisis"] = "crises", ["criterion"] = "criteria", ["phenomenon"] = "phenomena",
            ["matrix"] = "matrices", ["vertex"] = "vertices", ["quiz"] = "quizzes",
        };

    private static readonly HashSet<string> UncountableWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "sheep", "fish", "deer", "moose", "bison", "aircraft", "series", "species", "information",
        "equipment", "rice", "money", "news", "software", "feedback", "data",
    };

    private static readonly string[] SibilantEndings = { "s", "x", "z", "ch", "sh" };

    public static string Pluralize(string phrase)
    {
        int lastSpace = phrase.LastIndexOf(' ');
        string prefix = phrase.Substring(0, lastSpace + 1);
        string word = phrase.Substring(lastSpace + 1);

        return $"{prefix}{PluralizeWord(word)}";
    }

    private static string PluralizeWord(string word)
    {
        if (word.Length == 0 || UncountableWords.Contains(word))
        {
            return word;
        }

        if (IrregularPlurals.TryGetValue(word, out string? irregular))
        {
            return MatchCase(word, irregular);
        }

        bool isUpper = IsAllUpper(word);
        string lower = word.ToLowerInvariant();

        if (Array.Exists(SibilantEndings, ending => lower.EndsWith(ending, StringComparison.Ordinal)))
        {
            return $"{word}{(isUpper ? "ES" : "es")}";
        }

        if (lower.Length > 1 && lower[lower.Length - 1] == 'y' && !IsVowel(lower[lower.Length - 2]))
        {
            return $"{word.Substring(0, word.Length - 1)}{(isUpper ? "IES" : "ies")}";
        }

        return $"{word}{(isUpper ? "S" : "s")}";
    }

    private static string MatchCase(string original, string plural)
    {
        if (original.Length > 1 && IsAllUpper(original))
        {
            return plural.ToUpperInvariant();
        }

        return char.IsUpper(original[0])
            ? $"{char.ToUpperInvariant(plural[0])}{plural.Substring(1)}"
            : plural;
    }

    private static bool IsAllUpper(string word)
    {
        foreach (char character in word)
        {
            if (char.IsLetter(character) && !char.IsUpper(character))
            {
                return false;
            }
        }

        return word.Length > 1;
    }

    private static bool IsVowel(char character)
    {
        return "aeiou".IndexOf(character) >= 0;
    }
}
