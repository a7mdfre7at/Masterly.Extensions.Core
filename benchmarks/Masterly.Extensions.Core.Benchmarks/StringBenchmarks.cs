using System;
using BenchmarkDotNet.Attributes;

namespace Masterly.Extensions.Core.Benchmarks;

/// <summary>
/// The string helpers most likely to sit in a hot path: casing, slugs, similarity and templating.
/// </summary>
[MemoryDiagnoser]
public class StringBenchmarks
{
    private const string Identifier = "getHTTPResponseHeadersFromCache_v2";
    private const string Title = "Héllo, Wörld! The quick brown fox jumps over the lazy dog 2024";
    private const string Template = "Hi {Name}, your order {Order.Id} of {Order.Total:C} ships on {Order.ShipDate:yyyy-MM-dd}.";
    private readonly object _templateSource = new
    {
        Name = "Ahmad",
        Order = new { Id = 4711, Total = 129.95m, ShipDate = new DateTime(2024, 5, 17) },
    };

    [Benchmark]
    public string[] SplitWords()
    {
        return Identifier.SplitWords();
    }

    [Benchmark]
    public string? ToKebabCase()
    {
        return Identifier.ToKebabCase();
    }

    [Benchmark]
    public string ToSlug()
    {
        return Title.ToSlug();
    }

    [Benchmark]
    public int LevenshteinDistance()
    {
        return "international".LevenshteinDistance("interpretation");
    }

    [Benchmark]
    public string FormatWith()
    {
        return Template.FormatWith(_templateSource);
    }

    [Benchmark]
    public string Mask()
    {
        return "4111111111111111".Mask();
    }
}
