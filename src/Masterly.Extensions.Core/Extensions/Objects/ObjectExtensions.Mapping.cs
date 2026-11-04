using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Masterly.Extensions.Core.Internal;

namespace System;

public static partial class ObjectExtensions
{
    /// <summary>
    /// Creates a <typeparamref name="TDestination"/> and copies every public property with the same name
    /// (case-insensitive) — entity to DTO without a mapping library. Destination properties with a public setter,
    /// including an <c>init</c> setter (the object is brand new, as in an object initializer), are written;
    /// properties without a match, read-only properties and properties with a private, protected or internal setter
    /// are left as they are. Simple values are converted (int → string, string → enum, ...). Lists, arrays and sets
    /// are mapped item by item into new collections (<c>List&lt;OrderLine&gt;</c> → <c>OrderLineDto[]</c>,
    /// <c>HashSet&lt;T&gt;</c>, <c>Collection&lt;T&gt;</c>, any concrete <c>ICollection&lt;T&gt;</c> with a
    /// parameterless constructor), a dictionary is copied into a new dictionary of the same type (its values are
    /// copied by reference), and nested classes are mapped into new instances. A nested struct (or nullable struct)
    /// of another type is created and filled; a struct of the same type is copied by value, so the reference-type
    /// members inside it (lists, objects) are shared with the source. Collection types without
    /// <c>ICollection&lt;T&gt;</c> (<c>Queue&lt;T&gt;</c>, <c>Stack&lt;T&gt;</c>, immutable collections) and
    /// classes that derive from a framework collection (<c>List&lt;T&gt;</c>, <c>Collection&lt;T&gt;</c>,
    /// <c>HashSet&lt;T&gt;</c>, ...) and hold state of their own beyond it (any instance field, private or readonly,
    /// or settable property their own types declare, such as <c>class Team : List&lt;string&gt;</c> with a
    /// <c>Name</c>) are assigned by reference when the property has the same type. A class that implements
    /// <c>ICollection&lt;T&gt;</c> itself (its items in a private field) is rebuilt item by item into a new
    /// instance, so the copy never shares the source's collection.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every public property whose name matches is copied. When the source comes from a client (a request body),
    /// pass a DTO that holds only the fields the caller is allowed to set, or the client can set fields it should
    /// not (over-posting).
    /// </para>
    /// <para>
    /// A nested object of the same type is copied into a new instance only when its type has a public parameterless
    /// constructor and every field it holds is the backing field of an auto-property with a public getter and a
    /// public or <c>init</c> setter. Otherwise (private or readonly fields, private setters, no parameterless
    /// constructor) the reference is assigned, so no state is lost. A dictionary type that cannot be created (an
    /// immutable dictionary) and a dictionary that only implements <c>IDictionary&lt;TKey, TValue&gt;</c>
    /// (<c>JsonObject</c>, <c>ExpandoObject</c>) are also assigned by reference.
    /// </para>
    /// <para>
    /// Each source object, collection and dictionary is mapped once per destination type: when the graph reaches it
    /// again (a cycle or a back-reference such as <c>Employee.Manager</c> and <c>Manager.Reports</c>, a list shared
    /// by two properties, a list that contains itself), the copy made the first time is reused, so the result has
    /// the same shape as the source.
    /// </para>
    /// <para>
    /// A source that implements <see cref="IEnumerable"/> is mapped by its properties when the destination (or the
    /// destination property) is not a collection type. When a class hides a base property with <c>new</c>, or has
    /// properties whose names differ only in case, the exact-case match wins, then the property of the most-derived
    /// type.
    /// </para>
    /// <para>
    /// Framework types are the types of assemblies signed by Microsoft as part of .NET (the runtime, .NET Framework,
    /// ASP.NET Core, <c>Microsoft.Extensions</c>), decided by the assembly, not by the namespace: your own types are
    /// never framework types, even in a <c>System</c> or <c>Microsoft</c> namespace. An exception thrown by your own
    /// code during the mapping (a getter, a constructor, an <c>Add</c> method, or the setter of a type that is not a
    /// framework type, such as a domain rule that throws <see cref="ArgumentOutOfRangeException"/>) propagates
    /// unchanged, never wrapped in a <see cref="TargetInvocationException"/>; a setter of a framework type that
    /// rejects the value throws the <see cref="InvalidOperationException"/> described below.
    /// </para>
    /// </remarks>
    /// <example><c>OrderDto dto = order.MapTo&lt;OrderDto&gt;();</c></example>
    /// <typeparam name="TDestination">The type to create. Needs a public parameterless constructor.</typeparam>
    /// <param name="source">The object to copy from. To map a collection into a collection of DTOs, map each item:
    /// <c>source.Select(item =&gt; item.MapTo&lt;TDestination&gt;())</c>.</param>
    /// <returns>The new object.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="source"/> is a collection (any
    /// <see cref="IEnumerable"/> other than a string) and <typeparamref name="TDestination"/> is a collection
    /// type.</exception>
    /// <exception cref="InvalidCastException">A value cannot be converted, <c>null</c> is mapped to a non-nullable
    /// value type (also a <c>null</c> item into a collection of a value type), a collection or object is mapped to
    /// a simple property such as a string, or an object that is not a collection is mapped to a collection property
    /// (also a DTO mapped to a property whose domain type implements <see cref="IEnumerable"/>). The message names
    /// the property.</exception>
    /// <exception cref="InvalidOperationException">A nested type has no parameterless constructor, a collection
    /// property has an unsupported type, a dictionary is mapped to a different dictionary type, a setter of a
    /// framework type rejects the value, or the objects or collections nest deeper than 16 levels. The message names
    /// the property.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static TDestination MapTo<TDestination>(this object source)
        where TDestination : new()
    {
        Check.NotNull(source);

        if (source is IEnumerable and not string && ObjectMapper.IsCollectionType(typeof(TDestination)))
        {
            throw new ArgumentException(
                "MapTo maps a single object, not a collection. "
                + "Map each item instead: source.Select(item => item.MapTo<TDestination>()).",
                nameof(source));
        }

        TDestination destination = new TDestination();
        object boxed = destination;
        ObjectMapper.Copy(source, boxed, skipNulls: false, targetIsNew: true);

        return (TDestination)boxed;
    }

    /// <summary>
    /// Copies the matching public properties of <paramref name="source"/> onto this object, with the same rules as
    /// <see cref="MapTo{TDestination}"/>, except that <c>init</c> setters are never written: this object already
    /// exists. By default <c>null</c> values in the source are skipped, which gives PATCH semantics for nullable
    /// source properties: only the fields the client sent are changed. In that mode a PATCH object is merged into
    /// the nested object the target already holds (deep PATCH), so its fields the source does not carry keep their
    /// values, while a complete value of the property type replaces an immutable value; collections are always
    /// replaced by a new mapped collection.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only <c>null</c> means "not sent". A non-nullable value-type property on the source (<c>bool</c>,
    /// <c>int</c>) is always copied — a PATCH DTO with <c>bool IsLocked</c> that the client leaves out writes
    /// <c>false</c>. Declare every PATCH property as nullable (<c>bool?</c>, <c>int?</c>, <c>string?</c>):
    /// </para>
    /// <code>
    /// public sealed class ProfilePatch
    /// {
    ///     public string? Name { get; set; }
    ///     public bool? IsLocked { get; set; }
    ///     public int? Age { get; set; }
    /// }
    ///
    /// profile.UpdateFrom(new ProfilePatch { Name = "Alice" }); // IsLocked and Age stay unchanged
    /// </code>
    /// <para>
    /// A nested source value is a PATCH object when it is an anonymous object or is not itself an instance of the
    /// property type (a PATCH DTO); any other value is a complete value. A PATCH object is merged into the object
    /// the property holds, also when the property is typed <c>object</c> or a base class, and for a <c>null</c>
    /// property it creates a new instance of the property type. A property typed <c>object</c> that is <c>null</c>
    /// (or holds a collection or a simple value) receives the anonymous object itself. An anonymous object the
    /// property already holds is a value, not an object to update: the next value, anonymous or not, replaces it.
    /// </para>
    /// <para>
    /// A complete value is merged in place only into an existing object of the same runtime type that has public
    /// non-<c>init</c> setters. Otherwise it replaces the existing value, copied as
    /// <see cref="MapTo{TDestination}"/> copies it: a value of another runtime type (the target holds a
    /// <c>Dog</c>, the source a <c>Cat</c>), and immutable values such as records with only <c>init</c> or
    /// positional properties (<c>record Money(decimal Amount, string Currency)</c>), a struct without public setters
    /// (also in a struct property that was never set), <c>JsonElement</c>, tuples, <c>KeyValuePair</c>,
    /// <c>BigInteger</c>, <c>Version</c> and classes with only get-only properties.
    /// </para>
    /// <para>
    /// The <c>init</c> setters of an existing nested object are never written either, and a PATCH object never
    /// replaces the object to get around them: an existing object without public non-<c>init</c> setters (an
    /// immutable record, an init-only class) is left unchanged by a PATCH object; pass a complete value of the
    /// property type to replace it. Objects of framework types (types of assemblies Microsoft signs as part of .NET,
    /// such as <c>CultureInfo</c> and <c>IPAddress</c>, as described for <see cref="MapTo{TDestination}"/>; not your
    /// own types in a <c>System</c> or <c>Microsoft</c> namespace) are never updated in place: a complete value
    /// replaces them and a PATCH object leaves them unchanged. Mapping a PATCH object to a property whose type
    /// implements <see cref="IEnumerable"/> throws, as described for <see cref="MapTo{TDestination}"/>.
    /// </para>
    /// <para>
    /// An object updated in place keeps its identity. When the same source object is also reached elsewhere in the
    /// source graph (for example in a collection, which is always replaced), that other place gets its own copy:
    /// <c>UpdateFrom</c> does not keep the sharing between an object updated in place and other references to the
    /// same source object.
    /// </para>
    /// <para>
    /// The source objects are not changed: only objects the target held before the call are updated in place. An
    /// object of the source graph, or a value the same call already assigned (a source object shared by reference, a
    /// copy, the target itself reached through a back-reference), is replaced by a later value instead of being
    /// merged into — for example when the target holds one address as both <c>Billing</c> and <c>Shipping</c> and
    /// the first update assigned a source object to it. (An object the target already shared with the source before
    /// the call is also the target's own, and is updated in place when the target reaches it first.)
    /// </para>
    /// <para>
    /// An exception thrown by your own code (a setter that enforces a domain rule, a getter, a constructor)
    /// propagates unchanged, as described for <see cref="MapTo{TDestination}"/>, so you can catch your own exception
    /// type; properties copied before it keep their new values.
    /// </para>
    /// <para>
    /// Every public property whose name matches is copied, through public non-<c>init</c> setters only. When the
    /// source comes from a client, pass a DTO that holds only the fields the caller is allowed to change, or the
    /// client can change fields it should not (over-posting).
    /// </para>
    /// </remarks>
    /// <example><c>customer.UpdateFrom(patchRequest);</c></example>
    /// <typeparam name="T">The target type.</typeparam>
    /// <param name="target">The object to update.</param>
    /// <param name="source">The object to copy from.</param>
    /// <param name="ignoreNullValues"><c>true</c> to leave a property unchanged when the source value is
    /// <c>null</c> and to merge into existing nested objects as described in the remarks; <c>false</c> to copy
    /// <c>null</c> values and replace nested objects with new ones.</param>
    /// <returns><paramref name="target"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="source"/> is
    /// <c>null</c>.</exception>
    /// <exception cref="InvalidCastException">A value cannot be converted, or (with
    /// <paramref name="ignoreNullValues"/> <c>false</c>) <c>null</c> is copied to a non-nullable value-type
    /// property, or a collection or object is copied to a simple property, or an object that is not a collection to
    /// a collection property (also a DTO or anonymous object to a property whose domain type implements
    /// <see cref="IEnumerable"/>). The message names the property.</exception>
    /// <exception cref="InvalidOperationException">A nested type has no parameterless constructor, a collection
    /// property has an unsupported type, a dictionary is mapped to a different dictionary type, a setter of a
    /// framework type rejects the value, or the objects or collections nest deeper than 16 levels. The message names
    /// the property.</exception>
    [RequiresUnreferencedCode(TrimWarnings.Reflection)]
    [RequiresDynamicCode(TrimWarnings.Reflection)]
    public static T UpdateFrom<T>(this T target, object source, bool ignoreNullValues = true)
        where T : class
    {
        Check.NotNull(target);
        Check.NotNull(source);

        ObjectMapper.Copy(source, target, ignoreNullValues, targetIsNew: false);
        return target;
    }
}
