using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;

namespace Masterly.Extensions.Core.Benchmarks;

/// <summary>
/// Sequence helpers over a 10,000-item list, plus the tree and graph algorithms.
/// </summary>
[MemoryDiagnoser]
public class CollectionBenchmarks
{
    private const int ItemCount = 10_000;
    private const int WindowSize = 7;

    private readonly int[] _numbers = Enumerable.Range(0, ItemCount).ToArray();
    private readonly List<Project> _projects = BuildProjects(200);
    private readonly List<Product> _before = BuildProducts(ItemCount, 0);
    private readonly List<Product> _after = BuildProducts(ItemCount, 1);

    [Benchmark]
    public double MovingAverage()
    {
        double last = 0;
        foreach (IReadOnlyList<int> window in _numbers.Window(WindowSize))
        {
            last = window.Average();
        }

        return last;
    }

    [Benchmark]
    public int RunningTotal()
    {
        int last = 0;
        foreach (int total in _numbers.Scan((sum, value) => sum + value))
        {
            last = total;
        }

        return last;
    }

    [Benchmark]
    public double Percentile95()
    {
        return _numbers.Percentile(95);
    }

    [Benchmark]
    public IReadOnlyList<Project> TopologicalSort()
    {
        return _projects.TopologicalSort(project => project.References);
    }

    [Benchmark]
    public CollectionDiff<Product> DiffWith()
    {
        return _before.DiffWith(_after, product => product.Id);
    }

    [Benchmark]
    public string ToCsv()
    {
        return _before.Take(1_000).ToCsv();
    }

    private static List<Project> BuildProjects(int count)
    {
        List<Project> projects = new List<Project>(count);
        for (int i = 0; i < count; i++)
        {
            projects.Add(new Project($"Project{i}"));
        }

        // Every project references the two before it: a wide, acyclic graph.
        for (int i = 2; i < count; i++)
        {
            projects[i].References.Add(projects[i - 1]);
            projects[i].References.Add(projects[i - 2]);
        }

        return projects;
    }

    private static List<Product> BuildProducts(int count, int priceOffset)
    {
        List<Product> products = new List<Product>(count);
        for (int i = 0; i < count; i++)
        {
            // Every tenth product changes price between "before" and "after".
            decimal price = 10m + i + (i % 10 == 0 ? priceOffset : 0);
            products.Add(new Product(i, $"Product {i}", price));
        }

        return products;
    }

    public sealed class Project
    {
        public Project(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public List<Project> References { get; } = new List<Project>();
    }

    public sealed record Product(int Id, string Name, decimal Price);
}
