# Masterly.Extensions.Core

A rich, dependency-free set of C# extension methods for strings, collections, dictionaries, objects, types, dates, numbers, tasks and exceptions. No `using` needed: extensions live in the namespace of the type they extend.

```csharp
var (user, orders) = await (GetUserAsync(id), GetOrdersAsync(id));   // concurrent, typed results
string[] pages = await urls.Select(FetchAsync);                       // await a list of tasks
await 2.Seconds();                                                     // await a TimeSpan
using (await _lock.LockAsync()) { }                                    // async lock
var squares = from i in 0..10 where i % 2 == 0 select i * i;           // LINQ on ranges
var (name, domain) = email.Split('@');                                 // deconstruct arrays
foreach (var (status, group) in orders.GroupBy(o => o.Status)) { }     // deconstruct groupings
Stack<int> stack = new Stack<int> { 1, 2, 3 };                         // collection initializers everywhere
await foreach (long tick in 5.Seconds()) { }                           // a periodic timer
Config c = await LoadAsync().Then(Parse).Catch<ParseException, Config>(ex => Config.Default);
Func<Task<Config>> loadOnce = load.SingleFlight();                     // concurrent callers share one call
Console.WriteLine(latencies.ToSparkline());                            // ▁▅▃█▂
Console.WriteLine(hits.ToBarChart(h => h.Method, h => h.Count, 20));   // GET   ████████████████████  1,240
if (name.IsBlank) { }                                                  // C# 14 extension property
Dictionary<string, string> settings = defaults + overrides;            // C# 14 extension operator
string[] bodies = await urls.SelectAsync(FetchAsync, maxConcurrency: 4);
Order order = await Retry.ExecuteAsync(() => api.GetOrderAsync(id), 3, 200.Milliseconds());
before.CompareProperties(after);       // [Email: "a@x" -> "b@x", Address.City: "Amman" -> "Irbid"]
CollectionDiff<Product> diff = saved.DiffWith(incoming, p => p.Id);   // added / removed / changed
"getHTTPResponse".ToKebabCase();       // "get-http-response"
"box".ToQuantity(2);                   // "2 boxes"
123.ToWords();                         // "one hundred twenty-three"
```

Full documentation with verified examples: [a7mdfre7at.github.io/Masterly.Extensions.Core](https://a7mdfre7at.github.io/Masterly.Extensions.Core/).
Upgrading from 1.x: [changelog](https://github.com/a7mdfre7at/Masterly.Extensions.Core/blob/master/CHANGELOG.md).
