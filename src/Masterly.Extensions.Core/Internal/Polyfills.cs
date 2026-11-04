#if NETSTANDARD2_1
namespace System.Runtime.CompilerServices;

/// <summary>
/// Lets <c>Check</c> report the caller's argument name on netstandard2.1,
/// where this attribute does not exist yet. The compiler only needs the type to be present.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
internal sealed class CallerArgumentExpressionAttribute : Attribute
{
    public CallerArgumentExpressionAttribute(string parameterName)
    {
        ParameterName = parameterName;
    }

    public string ParameterName { get; }
}
#endif
