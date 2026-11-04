# Masterly.Extensions.Core

A rich, dependency-free set of C# extension methods for strings, collections, dictionaries, objects, types, dates, numbers, tasks and exceptions.

<img src="https://raw.githubusercontent.com/a7mdfre7at/Masterly.Extensions.Core/master/repo_image.png" width="200" height="180">

[![Nuget](https://img.shields.io/nuget/v/Masterly.Extensions.Core?style=flat-square)](https://www.nuget.org/packages/Masterly.Extensions.Core) ![Nuget](https://img.shields.io/nuget/dt/Masterly.Extensions.Core?label=nuget%20downloads&style=flat-square) ![GitHub last commit](https://img.shields.io/github/last-commit/a7mdfre7at/Masterly.Extensions.Core?style=flat-square) ![GitHub](https://img.shields.io/github/license/a7mdfre7at/Masterly.Extensions.Core?style=flat-square) [![Build](https://github.com/a7mdfre7at/Masterly.Extensions.Core/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/a7mdfre7at/Masterly.Extensions.Core/actions/workflows/build.yml) [![CodeQL Analysis](https://github.com/a7mdfre7at/Masterly.Extensions.Core/actions/workflows/codeql-analysis.yml/badge.svg?branch=master)](https://github.com/a7mdfre7at/Masterly.Extensions.Core/actions/workflows/codeql-analysis.yml) [![Publish to NuGet](https://github.com/a7mdfre7at/Masterly.Extensions.Core/actions/workflows/publish.yml/badge.svg?branch=master)](https://github.com/a7mdfre7at/Masterly.Extensions.Core/actions/workflows/publish.yml)

## Give a Star! :star:

If you like or are using this project please give it a star. Thanks!

## Install

```bash
dotnet add package Masterly.Extensions.Core
```

Works on every .NET Core 3.0+ / .NET 5+ app (netstandard2.1), with an optimized build for .NET 10. No third-party dependencies.

Upgrading from 1.x? Read the [changelog](CHANGELOG.md#200---unreleased): 2.0 fixes many bugs and changes some behavior.

## A taste

```csharp
// Await several tasks at once — they run concurrently, results come back typed.
var (user, orders, settings) = await (GetUserAsync(id), GetOrdersAsync(id), GetSettingsAsync(id));

// foreach over a range.
foreach (int i in 0..5) { /* 0, 1, 2, 3, 4 */ }

// Fluent time, with no hidden clock.
DateTime due = 3.Days().After(now).AddBusinessDays(2);
string label = comment.CreatedAt.ToRelativeTime(now);                  // "5 minutes ago"

// What changed between two versions of a list?
CollectionDiff<Product> diff = saved.DiffWith(incoming, p => p.Id);   // Added / Removed / Changed / Unchanged

// Build order with cycle detection.
IReadOnlyList<Project> order = projects.TopologicalSort(p => p.References);

// Case conversion that understands acronyms.
"getHTTPResponse".ToKebabCase();                                        // "get-http-response"
"Héllo, Wörld! 2024".ToSlug();                                          // "hello-world-2024"
"4111111111111111".Mask();                                              // "************1111"
"color".Similarity("colour");                                           // 0.83
```

## Conventions

- **No `using` needed.** Each class lives in the namespace of the type it extends (`System`, `System.Collections.Generic`, `System.Linq`, `System.Threading.Tasks`, ...). The exception is `GetPropertyValue`/`SetPropertyValue`, which are in `System.Reflection`.
- **Null handling.** Invalid arguments throw `ArgumentNullException` / `ArgumentOutOfRangeException` with the parameter name. String predicates such as `ContainsIgnoreCase` return `false` for a `null` string instead of throwing. Every signature carries nullable annotations.
- **Culture.** Comparisons are ordinal and formatting is invariant unless a method takes a culture or comparison option.
- **No clock.** Methods that need "now" take it as a parameter, so your code stays testable.

## API

### String Extensions

| Method | Example |
|--------|---------|
| `ContainsIgnoreCase` | `"Hello".ContainsIgnoreCase("ELL")` → `true` |
| `ContainsAny` | `"a.txt".ContainsAny(StringComparison.Ordinal, ".txt", ".md")` → `true` |
| `Contains(params)` | `"abc".Contains("x", "b")` → `true` |
| `EqualsIgnoreCase` | `"abc".EqualsIgnoreCase("ABC")` → `true` |
| `StartsWith(params)` / `StartsWithIgnoreCase` | `"http://x".StartsWithIgnoreCase("HTTP://", "HTTPS://")` → `true` |
| `EndsWith(params)` / `EndsWithIgnoreCase` | `"photo.JPG".EndsWithIgnoreCase(".jpg", ".png")` → `true` |
| `IsBase64` | `"SGVsbG8=".IsBase64()` → `true` |
| `IsNullOrEmpty` / `IsNullOrWhiteSpace` | `name.IsNullOrWhiteSpace()` |
| `EnsureStartsWith` / `EnsureEndsWith` | `"path".EnsureEndsWith('/')` → `"path/"` |
| `Left` / `Right` | `"abcdef".Left(2)` → `"ab"` |
| `Truncate` / `TruncateFromBeginning` | `"abcdef".Truncate(3)` → `"abc"` |
| `TruncateWithPostfix` | `"Hello world".TruncateWithPostfix(8)` → `"Hello..."` |
| `RemovePreFix` / `RemovePostFix` | `"UserService".RemovePostFix("Service")` → `"User"` |
| `ReplaceFirst` | `"a-b-c".ReplaceFirst("-", "+")` → `"a+b-c"` |
| `Between` | `"key=[value]".Between("[", "]")` → `"value"` |
| `NthIndexOf` | `"a.b.c".NthIndexOf('.', 2)` → `3` |
| `NormalizeLineEndings` | converts `\r\n`, `\r`, `\n` to `Environment.NewLine` |
| `Split(string)` / `SplitToLines` | `"a\nb\r\nc".SplitToLines()` → `["a", "b", "c"]` |
| `SplitWords` | `"getHTTPResponse_v2".SplitWords()` → `["get", "HTTP", "Response", "v2"]` |
| `ToCamelCase` | `"HTTP response"` → `"httpResponse"` |
| `ToPascalCase` | `"http_response"` → `"HttpResponse"` |
| `ToKebabCase` | `"HTMLParser"` → `"html-parser"` |
| `ToSnakeCase` | `"ThisIsIt"` → `"this_is_it"` |
| `ToConstantCase` | `"maxRetryCount"` → `"MAX_RETRY_COUNT"` |
| `ToTrainCase` | `"contentType"` → `"Content-Type"` |
| `ToTitleCase` | `"user_first_name"` → `"User First Name"` |
| `ToSentenceCase` | `"ThisIsSampleSentence"` → `"This is sample sentence"` |
| `FirstCharToUpper` | `"hello"` → `"Hello"` |
| `ToSlug` | `"Héllo, Wörld! 2024".ToSlug()` → `"hello-world-2024"` |
| `RemoveDiacritics` | `"Crème brûlée"` → `"Creme brulee"` |
| `Mask` | `"4111111111111111".Mask()` → `"************1111"` |
| `MaskEmail` | `"ahmad@example.com".MaskEmail()` → `"a****@example.com"` |
| `LevenshteinDistance` | `"kitten".LevenshteinDistance("sitting")` → `3` |
| `Similarity` | `"color".Similarity("colour")` → `0.83` |
| `ToEnum<T>` | `"Monday".ToEnum<DayOfWeek>()` |
| `ToMd5` / `ToSha256` | upper-case hex digests of the UTF-8 bytes |
| `GetBytes` | `"abc".GetBytes()` (UTF-8) or `GetBytes(encoding)` |
| `FromJson<T>` | `json.FromJson<Order>()` (System.Text.Json) |

### Enumerable Extensions

| Method | Example |
|--------|---------|
| `WhereIf` | `users.WhereIf(onlyActive, u => u.IsActive)` — also on `IQueryable` (EF Core) |
| `Partition` | `var (adults, minors) = people.Partition(p => p.Age >= 18);` |
| `Pairwise` | `readings.Pairwise((before, after) => after - before)` |
| `DiffWith` | `saved.DiffWith(incoming, p => p.Id)` → `Added`, `Removed`, `Changed`, `Unchanged`, `HasChanges` |
| `TopologicalSort` | `projects.TopologicalSort(p => p.References)`; throws `CyclicDependencyException` with the cycle |
| `RecursiveJoin` | builds a tree from a flat list: `items.RecursiveJoin(x => x.Id, x => x.ParentId, (x, children) => new Node(x, children))` |
| `RecursiveSelect` | flattens a tree depth-first: `roots.RecursiveSelect(n => n.Children)` |
| `Union(item)` | `ids.Union(42)` |
| `IsEmpty` | `items.IsEmpty()` |
| `Split(size)` | `array.Split(100)` → chunks of 100 |
| `MatchAny` | `tags.MatchAny("urgent", "bug")` |
| `MatchAll` | same items with the same counts, any order |
| `AllIn` | every item is one of the given values |
| `ContainsAll` | contains every one of the given values |
| `ToHtmlTable` | renders objects as an HTML-encoded `<table>` |

### Collection & List Extensions

| Method | Example |
|--------|---------|
| `IsNullOrEmpty` | `list.IsNullOrEmpty()` |
| `AddIfNotContains` | `roles.AddIfNotContains("admin")` |
| `RemoveAll(predicate)` / `RemoveAll(items)` | `cart.RemoveAll(i => i.Quantity == 0)` |
| `InsertRange` | `list.InsertRange(index, items)` on any `IList<T>` |
| `FindIndex` | `list.FindIndex(x => x.Id == id)` |
| `AddFirst` / `AddLast` | `list.AddFirst(item)` |
| `InsertBefore` / `InsertAfter` | `steps.InsertAfter(s => s.Name == "Build", testStep)` |
| `ReplaceOne` / `ReplaceWhile` | `list.ReplaceWhile(x => x.IsStale, x => x.Refresh())` |
| `MoveItem` | `list.MoveItem(x => x.Id == id, 0)` → `true` if found |
| `GetOrAdd` | `list.GetOrAdd(x => x.Key == key, () => new Item(key))` |

### Dictionary Extensions

| Method | Example |
|--------|---------|
| `GetOrDefault` | `settings.GetOrDefault("theme")` |
| `GetOrAdd` | `cache.GetOrAdd(key, k => Load(k))` (thread-safe on `ConcurrentDictionary`) |
| `TryGetValue<T>` | `values.TryGetValue("count", out int count)` |
| `ToObject<T>` | `new Dictionary<string, object?> { ["Age"] = "42" }.ToObject<Person>()` |
| `ToQueryString` | `params.ToQueryString()` → `q=a%26b&page=2` |
| `NameValueCollection.ToQueryString` | repeats keys with several values |

### Object Extensions

| Method | Example |
|--------|---------|
| `Is<T>` / `Is(type)` | `shape.Is<Circle>()` |
| `As<T>` | `obj.As<Order>()` |
| `To<T>` / `To(type)` | `"42".To<int>()`, `"1".To<DayOfWeek>()`, `"01:30:00".To<TimeSpan>()` |
| `IsIn` | `status.IsIn(Status.Active, Status.Pending)` |
| `If` | `query.If(sortByName, q => q.OrderBy(x => x.Name))` |
| `AsDictionary` | property names → values |
| `ToQueryString` | `new { Page = 2, Ids = new[] { 1, 2 } }.ToQueryString()` → `Page=2&Ids=1&Ids=2` |
| `TrimStringProperties` | trims every writable string property in place |
| `IsNumber` | `value.IsNumber()` |
| `ToJsonString` | `order.ToJsonString()` (System.Text.Json) |
| `GetPropertyValue` / `SetPropertyValue` | `using System.Reflection;` — read or write a property by name |

### Type & Enum Extensions

| Method | Example |
|--------|---------|
| `IsAssignableTo<T>` / `IsAssignableTo(type)` | `type.IsAssignableTo<IDisposable>()` |
| `IsAssignableToGenericType` | `typeof(List<int>).IsAssignableToGenericType(typeof(IEnumerable<>))` → `true` |
| `GetInterfacesAndAbstractClasses` | interfaces plus abstract base classes |
| `GetFullNameWithAssemblyName` | `"MyApp.Order, MyApp"` |
| `IsComplex` | `false` for primitives, enums, string, decimal, dates, Guid, Uri |
| `GetDescription` | reads `[Description("...")]`, falls back to the name |
| `GetFlags` | `(Read \| Write).GetFlags()` → `[Read, Write]` |

### Date & Time Extensions

| Method | Example |
|--------|---------|
| `Milliseconds` … `Weeks` | `5.Minutes()`, `1.5.Hours()`, `2.Weeks()` |
| `Before` / `After` | `2.Hours().Before(now)` |
| `StartOfDay` / `EndOfDay` | `date.EndOfDay()` → 23:59:59.9999999 |
| `StartOfWeek` / `EndOfWeek` | `date.StartOfWeek()` (Monday), `date.StartOfWeek(DayOfWeek.Sunday)` |
| `StartOfMonth` / `EndOfMonth` / `StartOfYear` / `EndOfYear` | `date.EndOfMonth()` |
| `IsWeekend` | `date.IsWeekend()` |
| `AddBusinessDays` | Friday `.AddBusinessDays(1)` → Monday |
| `Age` | `birthDate.Age(today)` |
| `ToRelativeTime` | `"just now"`, `"5 minutes ago"`, `"yesterday"`, `"in 3 days"` |

### Number & Comparable Extensions

| Method | Example |
|--------|---------|
| `ToOrdinal` | `21.ToOrdinal()` → `"21st"` |
| `ToFileSize` | `1536L.ToFileSize()` → `"1.5 KB"` |
| `IsBetween` | `age.IsBetween(18, 65)` |
| `Clamp` | `150.Clamp(0, 100)` → `100` |
| Range `foreach` | `foreach (int i in 0..10)` (end is exclusive) |

### Task Extensions

| Method | Example |
|--------|---------|
| `await (t1, t2, ...)` | `var (a, b) = await (GetAAsync(), GetBAsync());` — 2 to 5 tasks |
| `WithTimeout` | `await SendAsync().WithTimeout(5.Seconds());` → `TimeoutException` if slow |
| `Forget` | `SendTelemetryAsync().Forget(ex => logger.LogError(ex, "Telemetry failed"));` |

### Exception Extensions

| Method | Example |
|--------|---------|
| `GetAllMessages` | `"Could not save order --> Connection refused"` |
| `FindInnerException<T>` | `ex.FindInnerException<SqlException>()` |

## Building from source

```bash
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test --no-restore            # needs the .NET 8 and .NET 10 runtimes
```

The build treats warnings as errors and enforces the code style in `.editorconfig`.

## License

MIT
**Free Software, Hell Yeah!**
