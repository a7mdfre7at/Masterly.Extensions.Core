using BenchmarkDotNet.Running;

namespace Masterly.Extensions.Core.Benchmarks;

/// <summary>
/// Entry point. Run every benchmark with <c>dotnet run -c Release --project benchmarks/Masterly.Extensions.Core.Benchmarks</c>,
/// or pick one with <c>-- --filter *StringBenchmarks*</c>.
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
