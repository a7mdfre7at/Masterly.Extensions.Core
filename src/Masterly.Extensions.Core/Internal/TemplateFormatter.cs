using System;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Fills "{Name}", "{Name:format}" and "{Address.City}" placeholders from an object's properties
/// or a dictionary's keys. "{{" and "}}" are literal braces, as in <see cref="string.Format(string, object)"/>.
/// </summary>
internal static class TemplateFormatter
{
    private const char Open = '{';
    private const char Close = '}';
    private const char FormatSeparator = ':';
    private const char PathSeparator = '.';

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    public static string Format(string template, object source, IFormatProvider provider)
    {
        StringBuilder result = new StringBuilder(template.Length);
        int index = 0;

        while (index < template.Length)
        {
            index = AppendNext(result, template, index, source, provider);
        }

        return result.ToString();
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static int AppendNext(StringBuilder result, string template, int index, object source, IFormatProvider provider)
    {
        char current = template[index];
        bool isDoubled = index + 1 < template.Length && template[index + 1] == current;

        if ((current == Open || current == Close) && isDoubled)
        {
            result.Append(current);
            return index + 2;
        }

        if (current == Close)
        {
            throw new FormatException(
                $"Unexpected closing brace at position {index}. Write two closing braces for a literal one.");
        }

        if (current != Open)
        {
            result.Append(current);
            return index + 1;
        }

        int closeIndex = template.IndexOf(Close, index + 1);
        if (closeIndex < 0)
        {
            throw new FormatException($"The placeholder at position {index} is not closed.");
        }

        string placeholder = template.Substring(index + 1, closeIndex - index - 1);
        result.Append(FormatPlaceholder(placeholder, source, provider));
        return closeIndex + 1;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static string FormatPlaceholder(string placeholder, object source, IFormatProvider provider)
    {
        int separatorIndex = placeholder.IndexOf(FormatSeparator);
        string path = (separatorIndex < 0 ? placeholder : placeholder.Substring(0, separatorIndex)).Trim();
        string? format = separatorIndex < 0 ? null : placeholder.Substring(separatorIndex + 1);

        if (path.Length == 0)
        {
            throw new FormatException("A placeholder needs a name, such as {Name}.");
        }

        object? value = Resolve(source, path);
        if (value is IFormattable formattable && format is not null)
        {
            return formattable.ToString(format, provider);
        }

        return Convert.ToString(value, provider) ?? string.Empty;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static object? Resolve(object source, string path)
    {
        object? current = source;
        foreach (string segment in path.Split(PathSeparator))
        {
            if (current is null)
            {
                return null;
            }

            current = ReadMember(current, segment, path);
        }

        return current;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    private static object? ReadMember(object target, string name, string path)
    {
        if (target is IDictionary dictionary)
        {
            return dictionary.Contains(name)
                ? dictionary[name]
                : throw new FormatException($"Placeholder '{path}': the dictionary has no key '{name}'.");
        }

        PropertyInfo? property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (property is null || property.GetIndexParameters().Length > 0)
        {
            throw new FormatException(
                $"Placeholder '{path}': type '{target.GetType().Name}' has no public property '{name}'.");
        }

        return property.GetValue(target);
    }

    public static IFormatProvider DefaultProvider => CultureInfo.CurrentCulture;
}
