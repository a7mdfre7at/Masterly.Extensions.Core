using System;
using System.Collections.Generic;
using BenchmarkDotNet.Attributes;

namespace Masterly.Extensions.Core.Benchmarks;

/// <summary>
/// The reflection- and JSON-based object helpers, which are the most expensive calls in the library.
/// </summary>
[MemoryDiagnoser]
public class ObjectBenchmarks
{
    private readonly Customer _before = new Customer
    {
        Id = 7,
        Name = "Ahmad",
        Email = "ahmad@example.com",
        Password = "hunter2",
        Address = new Address { City = "Amman", Street = "Rainbow St" },
        Tags = new List<string> { "vip", "early-adopter" },
    };

    private readonly Customer _after = new Customer
    {
        Id = 7,
        Name = "Ahmad",
        Email = "ahmad@masterly.dev",
        Password = "hunter2",
        Address = new Address { City = "Irbid", Street = "Rainbow St" },
        Tags = new List<string> { "vip", "early-adopter" },
    };

    [Benchmark]
    public IReadOnlyList<PropertyChange> CompareProperties()
    {
        return _before.CompareProperties(_after);
    }

    [Benchmark]
    public Customer DeepClone()
    {
        return _before.DeepClone();
    }

    [Benchmark]
    public string ToSafeJson()
    {
        return _before.ToSafeJson();
    }

    [Benchmark]
    public string ToQueryString()
    {
        return _before.ToQueryString();
    }

    public sealed class Customer
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public Address? Address { get; set; }

        public List<string> Tags { get; set; } = new List<string>();
    }

    public sealed class Address
    {
        public string City { get; set; } = string.Empty;

        public string Street { get; set; } = string.Empty;
    }
}
