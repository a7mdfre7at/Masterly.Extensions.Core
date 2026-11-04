using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Turns "lastName desc, age" into OrderBy/ThenBy calls. Only public readable properties of a comparable type (or
/// typed <see cref="object"/>), optionally nested with dots, are accepted, matched case-insensitively, so a sort
/// string from a query parameter cannot run arbitrary code. An optional allow-list narrows the accepted paths further:
/// its entries are resolved to property paths that end at a sortable value, and a clause must resolve to one of those
/// exact property paths.
/// </summary>
internal static class SortExpressionBuilder
{
    private const string SortParameterName = "sort";
    private const string AllowListParameterName = "allowedProperties";
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;

    private static readonly char[] ClauseSeparators = { ',' };
    private static readonly char[] WordSeparators = { ' ', '\t' };

    private static readonly HashSet<Type> SortableTypes = new HashSet<Type>
    {
        typeof(string),
        typeof(decimal),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(TimeSpan),
        typeof(Guid),
    };

    private static readonly HashSet<string> SortableTypeNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "System.DateOnly",
        "System.TimeOnly",
    };

    /// <summary>
    /// Checks a caller's allow-list and resolves every entry to its property path on <paramref name="type"/>, checking
    /// that the path ends at a sortable value, so a stale, misspelled or non-sortable entry fails immediately, even
    /// when no sort is requested. The result is passed to <see cref="Apply{T}"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="allowedProperties"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException">An entry is <c>null</c> or white space, does not name a unique readable
    /// public property path, or names one that is not a sortable value (parameter <c>allowedProperties</c>).
    /// </exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static AllowList CreateAllowList(Type type, string[] allowedProperties)
    {
        Check.NotNull(allowedProperties);

        if (allowedProperties.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "The allowed property names cannot be null or white space.",
                nameof(allowedProperties));
        }

        string[] names = allowedProperties.Select(name => name.Trim()).ToArray();

        return new AllowList(names, ResolveAllowList(type, names));
    }

    /// <summary>
    /// Applies each clause of <paramref name="sort"/> as OrderBy/ThenBy. When <paramref name="allowList"/> is given, a
    /// clause is accepted only when it resolves to one of its exact property paths.
    /// </summary>
    /// <exception cref="ArgumentException">A clause is rejected (parameter <c>sort</c>).</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static IQueryable<T> Apply<T>(IQueryable<T> source, string sort, AllowList? allowList)
    {
        IReadOnlyList<string>? allowedNames = allowList?.Names;
        IQueryable<T> result = source;
        bool isFirst = true;

        foreach (string clause in sort.Split(ClauseSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            (string path, bool descending) = ParseClause(clause, sort);
            IReadOnlyList<PropertyInfo> properties = ResolveClausePath(typeof(T), path, allowedNames);
            EnsureAllowed(path, properties, allowList);

            LambdaExpression keySelector = BuildKeySelector(typeof(T), path, properties, allowedNames);
            string methodName = (isFirst ? "OrderBy" : "ThenBy") + (descending ? "Descending" : string.Empty);

            MethodInfo method = typeof(Queryable).GetMethods()
                .Single(candidate => candidate.Name == methodName && candidate.GetParameters().Length == 2)
                .MakeGenericMethod(typeof(T), keySelector.ReturnType);

            // Invoke returns the query built by Queryable.OrderBy/ThenBy, which is never null.
            result = (IQueryable<T>)method.Invoke(null, new object[] { result, keySelector })!;
            isFirst = false;
        }

        return result;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static (string Path, bool Descending) ParseClause(string clause, string sort)
    {
        string[] words = clause.Trim().Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || words.Length > 2)
        {
            throw new ArgumentException(
                $"Cannot read the sort clause '{clause.Trim()}' in '{sort}'.",
                SortParameterName);
        }

        string path = words[0];
        bool descending = path.StartsWith("-", StringComparison.Ordinal);
        path = path.TrimStart('-', '+');

        if (words.Length == 2)
        {
            descending = words[1].ToLowerInvariant() switch
            {
                "asc" or "ascending" => false,
                "desc" or "descending" => true,
                _ => throw new ArgumentException(
                    $"Unknown sort direction '{words[1]}' in '{sort}'. Use asc or desc.",
                    SortParameterName),
            };
        }

        return (path, descending);
    }

    /// <summary>
    /// Resolves every allow-list entry to its property path. An entry that names no unique readable public property
    /// path, or a path whose last property is not a sortable value (a navigation object or a collection), is a
    /// programming error, so it throws with parameter <c>allowedProperties</c>.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IReadOnlyList<IReadOnlyList<PropertyInfo>> ResolveAllowList(
        Type type,
        IReadOnlyList<string> allowedProperties)
    {
        List<IReadOnlyList<PropertyInfo>> allowedPaths = new List<IReadOnlyList<PropertyInfo>>();

        foreach (string allowed in allowedProperties)
        {
            (IReadOnlyList<PropertyInfo>? properties, string problem) = ResolvePath(type, allowed);
            if (properties is null)
            {
                throw new ArgumentException(
                    $"The allowed property '{allowed}' cannot be resolved on {type.Name}: {problem}.",
                    AllowListParameterName);
            }

            if (!IsSortable(properties[properties.Count - 1].PropertyType))
            {
                throw new ArgumentException(
                    $"The allowed property '{allowed}' on {type.Name} is not a sortable value.",
                    AllowListParameterName);
            }

            allowedPaths.Add(properties);
        }

        return allowedPaths;
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IReadOnlyList<PropertyInfo> ResolveClausePath(
        Type type,
        string path,
        IReadOnlyList<string>? allowedProperties)
    {
        (IReadOnlyList<PropertyInfo>? properties, string problem) = ResolvePath(type, path);
        if (properties is not null)
        {
            return properties;
        }

        // With an allow-list, a path that resolves to nothing is simply not allowed; the lookup detail is not shown.
        string reason = allowedProperties is null
            ? $"Cannot sort by '{path}': {problem}."
            : $"Cannot sort by '{path}'.";

        throw Reject(reason, allowedProperties);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static void EnsureAllowed(string path, IReadOnlyList<PropertyInfo> properties, AllowList? allowList)
    {
        if (allowList is null)
        {
            return;
        }

        if (!allowList.Paths.Any(allowed => IsSamePath(allowed, properties)))
        {
            throw Reject($"Cannot sort by '{path}'.", allowList.Names);
        }
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsSamePath(IReadOnlyList<PropertyInfo> left, IReadOnlyList<PropertyInfo> right)
    {
        return left.Count == right.Count
            && left.Zip(right, IsSameProperty).All(isSame => isSame);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsSameProperty(PropertyInfo left, PropertyInfo right)
    {
        return left.DeclaringType == right.DeclaringType
            && string.Equals(left.Name, right.Name, StringComparison.Ordinal);
    }

    /// <summary>
    /// Builds <c>item =&gt; item.A.B.C</c>. When an intermediate step can be <c>null</c>, the key becomes
    /// <c>item.A == null || item.A.B == null ? null : item.A.B.C</c> (lifting a value type to
    /// <see cref="Nullable{T}"/>), so in-memory sources sort missing values first instead of throwing, and ORMs still
    /// translate the condition.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static LambdaExpression BuildKeySelector(
        Type type,
        string path,
        IReadOnlyList<PropertyInfo> properties,
        IReadOnlyList<string>? allowedProperties)
    {
        ParameterExpression parameter = Expression.Parameter(type, "item");
        Expression body = parameter;
        List<Expression> nullableSteps = new List<Expression>();

        foreach (PropertyInfo property in properties)
        {
            if (body != parameter && CanBeNull(body.Type))
            {
                nullableSteps.Add(body);
            }

            body = Expression.Property(body, property);
        }

        if (!IsSortable(body.Type))
        {
            throw Reject($"Cannot sort by '{path}': it is not a sortable value.", allowedProperties);
        }

        return Expression.Lambda(GuardNullSteps(body, nullableSteps), parameter);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static Expression GuardNullSteps(Expression body, IReadOnlyList<Expression> nullableSteps)
    {
        if (nullableSteps.Count == 0)
        {
            return body;
        }

        Type keyType = CanBeNull(body.Type) ? body.Type : typeof(Nullable<>).MakeGenericType(body.Type);
        Expression anyStepIsNull = nullableSteps
            .Select(IsNull)
            .Aggregate(Expression.OrElse);

        return Expression.Condition(
            anyStepIsNull,
            Expression.Constant(null, keyType),
            body.Type == keyType ? body : Expression.Convert(body, keyType));
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static Expression IsNull(Expression step)
    {
        Expression nullConstant = Expression.Constant(null, step.Type);

        return step.Type.IsValueType
            ? Expression.Equal(step, nullConstant)
            : Expression.ReferenceEqual(step, nullConstant);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool CanBeNull(Type type)
    {
        return !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;
    }

    /// <summary>
    /// A key is sortable when it is a known simple type, implements <see cref="IComparable"/>, or implements
    /// <see cref="IComparable{T}"/> for its own type, also through a base type (the interface is contravariant). A key
    /// typed exactly <see cref="object"/> is accepted and compared at run time by <see cref="Comparer{T}.Default"/>, so
    /// its values must be comparable when the sort runs. Navigation objects and collections are rejected.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsSortable(Type type)
    {
        Type valueType = Nullable.GetUnderlyingType(type) ?? type;

        return valueType == typeof(object)
            || valueType.IsPrimitive
            || valueType.IsEnum
            || SortableTypes.Contains(valueType)
            || (valueType.FullName is not null && SortableTypeNames.Contains(valueType.FullName))
            || typeof(IComparable).IsAssignableFrom(valueType)
            || IsComparableToItself(valueType);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsComparableToItself(Type valueType)
    {
        if (valueType.IsPointer || valueType.IsByRef || valueType.IsByRefLike || valueType.ContainsGenericParameters)
        {
            return false;
        }

        return typeof(IComparable<>).MakeGenericType(valueType).IsAssignableFrom(valueType);
    }

    /// <summary>
    /// Resolves a dotted path to one property per step, or returns why it cannot be resolved.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static (IReadOnlyList<PropertyInfo>? Properties, string Problem) ResolvePath(Type type, string path)
    {
        List<PropertyInfo> properties = new List<PropertyInfo>();
        Type current = type;

        foreach (string name in path.Split('.'))
        {
            (PropertyInfo? property, string problem) = FindProperty(current, name);
            if (property is null)
            {
                return (null, problem);
            }

            properties.Add(property);
            current = property.PropertyType;
        }

        return (properties, string.Empty);
    }

    /// <summary>
    /// Finds a public readable property by name, case-insensitively. An exact-case match wins over other casings,
    /// then the most-derived declaring type wins over hidden (<c>new</c>) base properties. Properties inherited from
    /// base interfaces are searched when <paramref name="type"/> is an interface. Returns why the lookup failed when
    /// no single property matches.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static (PropertyInfo? Property, string Problem) FindProperty(Type type, string name)
    {
        List<PropertyInfo> matches = GetReadableProperties(type)
            .Where(candidate => string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
        {
            return (null, $"there is no readable public property '{name}'");
        }

        List<PropertyInfo> exactCase = matches
            .Where(candidate => string.Equals(candidate.Name, name, StringComparison.Ordinal))
            .ToList();
        List<PropertyInfo> pool = exactCase.Count > 0 ? exactCase : matches;
        List<PropertyInfo> mostDerived = pool
            .Where(candidate => pool.All(other => IsAtLeastAsDerived(candidate, other)))
            .ToList();

        return mostDerived.Count == 1
            ? (mostDerived[0], string.Empty)
            : (null, $"'{name}' matches more than one property");
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static IEnumerable<PropertyInfo> GetReadableProperties(Type type)
    {
        IEnumerable<PropertyInfo> properties = type.GetProperties(PublicInstance);
        if (type.IsInterface)
        {
            properties = properties.Concat(
                type.GetInterfaces().SelectMany(contract => contract.GetProperties(PublicInstance)));
        }

        return properties.Where(property =>
            property.GetGetMethod() is not null && property.GetIndexParameters().Length == 0);
    }

    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static bool IsAtLeastAsDerived(PropertyInfo candidate, PropertyInfo other)
    {
        return other.DeclaringType is null
            || (candidate.DeclaringType is not null && other.DeclaringType.IsAssignableFrom(candidate.DeclaringType));
    }

    /// <summary>
    /// Creates the documented <see cref="ArgumentException"/>. The allowed names are listed only when the caller gave
    /// an allow-list; otherwise the type's properties are not enumerated, so an error does not disclose the schema.
    /// </summary>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    private static ArgumentException Reject(string reason, IReadOnlyList<string>? allowedProperties)
    {
        string message = allowedProperties is null
            ? reason
            : $"{reason} Allowed: {string.Join(", ", allowedProperties)}.";

        return new ArgumentException(message, SortParameterName);
    }

    /// <summary>
    /// A caller's allow-list: the trimmed names, shown in error messages, and the property path each one resolves to.
    /// </summary>
    internal sealed class AllowList
    {
        public AllowList(IReadOnlyList<string> names, IReadOnlyList<IReadOnlyList<PropertyInfo>> paths)
        {
            Names = names;
            Paths = paths;
        }

        public IReadOnlyList<string> Names { get; }

        public IReadOnlyList<IReadOnlyList<PropertyInfo>> Paths { get; }
    }
}
