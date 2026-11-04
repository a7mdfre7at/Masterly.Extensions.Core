namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Messages for <c>[RequiresUnreferencedCode]</c> / <c>[RequiresDynamicCode]</c> on members that use reflection
/// or reflection-based JSON, so callers that trim or compile ahead of time get one consistent warning.
/// </summary>
internal static class TrimWarnings
{
    public const string Reflection =
        "This method reads the object's properties through reflection, which trimming can remove. "
        + "Keep the type's public properties with [DynamicallyAccessedMembers] or a TrimmerRootDescriptor.";

    public const string Json =
        "This method uses reflection-based System.Text.Json serialization, which trimming and ahead-of-time "
        + "compilation can break. Serialize with a source-generated JsonSerializerContext instead.";
}
