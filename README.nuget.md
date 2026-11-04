# Masterly.Extensions.Core

A rich, dependency-free set of C# extension methods for strings, collections, dictionaries, objects, types, dates, numbers, tasks and exceptions. No `using` needed: extensions live in the namespace of the type they extend.

```csharp
var (user, orders) = await (GetUserAsync(id), GetOrdersAsync(id));   // concurrent, typed results
foreach (int i in 0..5) { }                                            // ranges are enumerable
DateTime due = 3.Days().After(now).AddBusinessDays(2);                 // fluent time, no hidden clock
CollectionDiff<Product> diff = saved.DiffWith(incoming, p => p.Id);   // added / removed / changed
IReadOnlyList<Project> order = projects.TopologicalSort(p => p.References);
"getHTTPResponse".ToKebabCase();                                       // "get-http-response"
"Héllo, Wörld!".ToSlug();                                              // "hello-world"
"4111111111111111".Mask();                                             // "************1111"
```

Full API with examples: [documentation on GitHub](https://github.com/a7mdfre7at/Masterly.Extensions.Core#readme).
Upgrading from 1.x: [changelog](https://github.com/a7mdfre7at/Masterly.Extensions.Core/blob/master/CHANGELOG.md).
