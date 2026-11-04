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

C# lets extension methods power `await`, `foreach`, deconstruction and LINQ query syntax.
This library uses that to make everyday values work with them:

```csharp
// ── await anything sensible ─────────────────────────────────────────────
var (user, orders) = await (GetUserAsync(id), GetOrdersAsync(id));   // concurrent, typed results
string[] pages = await urls.Select(FetchAsync);                      // a whole list of tasks
await 2.Seconds();                                                   // a delay
await stoppingToken;                                                 // until shutdown is requested
using (await _lock.LockAsync()) { /* one caller at a time */ }       // async lock on SemaphoreSlim
int exitCode = await Process.Start("git", "pull");                   // a process → its exit code
await foreach (string line in streamReader) { }                      // a file, line by line
using (CultureInfo.GetCultureInfo("ar-JO").Use()) { }                // a temporary culture

// ── foreach, deconstruction and LINQ on ranges and lists ───────────────
foreach (int i in 0..5) { }                                          // 0, 1, 2, 3, 4
foreach (int i in (0..100).Step(5)) { }                              // 0, 5, 10, ... 95
var squares = from i in 0..10 where i % 2 == 0 select i * i;         // 0, 4, 16, 36, 64
var (name, domain) = "ahmad@example.com".Split('@');                 // "ahmad", "example.com"
foreach (DateTime day in start.To(end)) { }                          // every day, both ends included

// ── async work done right ───────────────────────────────────────────────
string[] bodies = await urls.SelectAsync(FetchAsync, maxConcurrency: 4);              // bounded, ordered
Order order = await Retry.ExecuteAsync(() => api.GetOrderAsync(id), 3, 200.Milliseconds()); // with backoff
var (report, elapsed) = await BuildReportAsync().Timed();                             // result + duration
byte[] file = await mirrors.Select(DownloadAsync).FirstSuccessful();                  // fastest healthy mirror
decimal price = await GetPriceAsync().WithFallback(0m, 2.Seconds());                  // never hang the page

// ── see your data ───────────────────────────────────────────────────────
Console.WriteLine(people.ToTable());      // ┌───────┬─────┐
                                          // │ Name  │ Age │
                                          // ├───────┼─────┤
                                          // │ Ahmad │  30 │
                                          // └───────┴─────┘
Console.WriteLine(root.ToTreeString(n => n.Children, n => n.Name));
                                          // src
                                          // ├── Strings
                                          // │   └── Casing.cs
                                          // └── Tasks
logger.LogInformation("{User}", user.ToSafeJson());   // {"Name":"Ahmad","Password":"***","ApiToken":"***"}

// ── APIs, mapping and security ──────────────────────────────────────────
Page<Order> page = db.Orders.SortBy(sort, "total", "createdAt").ToPage(pageNumber: 2, pageSize: 20);   // allow-list
Uri url = apiBase.Append("users", userId, "orders").WithQuery(new { status = "open", page = 2 });
OrderDto dto = order.MapTo<OrderDto>();               // entity → DTO without a mapping library
entity.UpdateFrom(patchRequest);                      // PATCH: nulls skipped, nested objects merged
bool genuine = body.VerifyHmacSha256(secret, Request.Headers["X-Signature"]);   // constant-time compare
int? size = query["size"].TryParse<int>();            // null instead of an exception
(booking.Start, booking.End).Overlaps((other.Start, other.End));                // ranges are tuples
Console.WriteLine(oldConfig.DiffLines(newConfig));   // - port: 80
                                                     // + port: 8080

// ── read what people type ───────────────────────────────────────────────
"1d 2h 30m".ToTimeSpan();                 // 1.02:30:00   and back: "1 day, 2 hours, 30 minutes"
"10 MB".ToByteCount();                    // 10485760
"/users/7/orders/99".ExtractWith("/users/{id}/orders/{orderId}");   // { id: "7", orderId: "99" }
commands.ClosestMatch("statsu");          // "status" (did you mean?)
latencies.Percentile(95);                 // p95, also Median() and StandardDeviation()

// ── objects ─────────────────────────────────────────────────────────────
before.CompareProperties(after);          // [Email: "a@x.com" -> "b@x.com", Address.City: "Amman" -> "Irbid"]
Customer copy = customer.DeepClone();     // nothing shared with the original
"Hi {Name}, you owe {Balance:C}".FormatWith(user);

// ── collections ─────────────────────────────────────────────────────────
CollectionDiff<Product> diff = saved.DiffWith(incoming, p => p.Id);   // Added / Removed / Changed / Unchanged
IReadOnlyList<Project> buildOrder = projects.TopologicalSort(p => p.References);
prices.Scan((sum, p) => sum + p);                                     // running totals
readings.Window(3).Select(w => w.Average());                          // moving average
File.WriteAllText("orders.csv", orders.ToCsv());                      // RFC 4180, safe against CSV injection

// ── text and numbers for people ─────────────────────────────────────────
"getHTTPResponse".ToKebabCase();      // "get-http-response"
"Héllo, Wörld! 2024".ToSlug();        // "hello-world-2024"
"4111111111111111".Mask();            // "************1111"
"box".ToQuantity(2);                  // "2 boxes"
123.ToWords();                        // "one hundred twenty-three"
2024.ToRoman();                       // "MMXXIV"
comment.CreatedAt.ToRelativeTime(now); // "5 minutes ago"
guid.ToShortId();                     // "WVc48X0DMUKeJzajOTX69A"
```

## Conventions

- **No `using` needed.** Each class lives in the namespace of the type it extends (`System`, `System.Collections.Generic`, `System.Linq`, `System.Threading.Tasks`, ...). The exception is `GetPropertyValue`/`SetPropertyValue`, which are in `System.Reflection`.
- **Null handling.** Invalid arguments throw `ArgumentNullException` / `ArgumentOutOfRangeException` with the parameter name. String predicates such as `ContainsIgnoreCase` return `false` for a `null` string instead of throwing. Every signature carries nullable annotations.
- **Culture.** Comparisons are ordinal and formatting is invariant unless a method takes a culture or comparison option.
- **No clock.** Methods that need "now" take it as a parameter, so your code stays testable.
- **Name clashes.** Method names avoid what .NET itself ships (for example .NET 9's `Index` and .NET 10's `Shuffle`). A few names
  also exist in other libraries: FluentAssertions has `As<T>()`, and System.Interactive (Ix) has `Scan`, `DistinctUntilChanged`
  and `IsEmpty`. If a call is ambiguous, call the method statically (`EnumerableExtenstions.Scan(...)`) or use a `using` alias.
  The same goes for the `Page<T>` type if your project imports its own `Page<T>`.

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
| `FormatWith` | `"Hi {Name}, you owe {Balance:C} for {Order.Id}".FormatWith(user)` — properties or dictionary keys; `{{`/`}}` for braces |
| `Pluralize` / `ToQuantity` | `"city".Pluralize()` → `"cities"`, `"person".ToQuantity(3)` → `"3 people"` |
| `IsValidCreditCard` | `"4111 1111 1111 1111".IsValidCreditCard()` → `true` (length + Luhn) |
| `FromRoman` | `"MMXXIV".FromRoman()` → `2024` |
| `FromShortId` | turns a `ToShortId()` string back into the `Guid` |
| `TryParse<T>` | `"42".TryParse<int>()` → `42`, `"abc".TryParse<int>()` → `null`; numbers, bool, Guid, dates, TimeSpan, enums (invariant culture) |
| `ToTimeSpan` | `"1d 2h 30m"`, `"90s"`, `"1.5 hours"`, `"1 day, 2 hours and 30 minutes"` → `TimeSpan` |
| `ToByteCount` | `"10 MB".ToByteCount()` → `10485760` (1024-based; reverse of `ToFileSize`) |
| `ExtractWith` | `"/users/7".ExtractWith("/users/{id}")` → `{ id: "7" }`, or `null` when it doesn't fit (reverse of `FormatWith`) |
| `ExtractEmails` / `ExtractUrls` | every e-mail address / URL in free text |
| `Wrap` | `text.Wrap(60)` — word-wraps to 60 columns |
| `ReverseText` | `"👍🏽 héllo".ReverseText()` → `"olléh 👍🏽"` (emoji and accents stay intact) |
| `WordCount` / `ReadingTime` | `article.ReadingTime()` → `TimeSpan` at 200 words per minute |
| `Compress` / `Decompress` | GZip + Base64 for large text; `Decompress` refuses output over 64 MB (zip-bomb guard) |
| `DiffLines` | `oldText.DiffLines(newText)` — line diff like `git diff` (`- `, `+ `, two spaces for unchanged) |
| `PrettyJson` / `MinifyJson` | re-format JSON; accented and non-Latin text stays readable, HTML-sensitive characters stay escaped |
| `TruncateWords` | `review.TruncateWords(5)` → `"The food was great and..."` |
| `Highlight` | `snippet.Highlight(query, "<mark>", "</mark>")` — HTML-encodes the text first, so the result is safe to render |
| `ToHmacSha256` / `VerifyHmacSha256` | webhook signatures: hex (any case), Base64 or `sha256=` prefix; compared in constant time |
| `FromHex` / `ToBase64Url` / `FromBase64Url` | `"ff00".FromHex()`, URL-safe Base64 without padding |
| `IsValidEmail` / `IsValidUrl` / `IsValidIban` / `IsValidJson` | practical validators (`IsValidIban` checks the mod-97 checksum) |

### Enumerable Extensions

| Method | Example |
|--------|---------|
| `WhereIf` | `users.WhereIf(onlyActive, u => u.IsActive)` — also on `IQueryable` (EF Core) |
| `Partition` | `var (adults, minors) = people.Partition(p => p.Age >= 18);` |
| `Pairwise` | `readings.Pairwise((before, after) => after - before)` |
| `SelectAsync` | `await urls.SelectAsync(FetchAsync, maxConcurrency: 4)` — at most 4 at once, results in input order, stops on first failure |
| `Scan` | `new[] { 1, 2, 3 }.Scan((sum, x) => sum + x)` → `1, 3, 6` |
| `Window` | `readings.Window(3)` → sliding windows of 3 |
| `DistinctUntilChanged` | `[1, 1, 2, 2, 1]` → `[1, 2, 1]`; or by key: `events.DistinctUntilChanged(e => e.Status)` |
| `CartesianProduct` | `sizes.CartesianProduct(colors)` → every (size, color) pair |
| `ToCsv` | RFC 4180 CSV with a header row; text starting with `=`, `+`, `-`, `@` is neutralized so spreadsheets don't run it |
| `ToTable` | box-drawn text table for consoles and logs; numbers right-aligned |
| `ToMarkdownTable` | GitHub-style Markdown table |
| `ToTreeString` | `root.ToTreeString(n => n.Children, n => n.Name)` — prints a tree like the `tree` command |
| `GroupAdjacent` | `[A, A, B, A]` → `(A: 2), (B: 1), (A: 1)` — runs of consecutive equal keys |
| `ClosestMatch` | `commands.ClosestMatch("statsu")` → `"status"`, or `null` if nothing is similar enough |
| `Median` / `Percentile` / `StandardDeviation` | `latencies.Percentile(95)` — for `double`, `int`, `long` and `decimal` sequences |
| `ToPage` | `orders.ToPage(2, 20)` → `Page<T>` with `Items`, `TotalCount`, `TotalPages`, `HasNext`, `HasPrevious` — on `IQueryable` too (COUNT + OFFSET in SQL) |
| `SortBy` | `query.SortBy(sort, "lastName", "age", "address.city")` — reads a `?sort=` parameter such as `"lastName desc, -age"`; give an allow-list in public APIs so clients can't sort by hidden fields; only comparable properties; null-safe nested paths; runs in SQL on `IQueryable` |
| `Iterate` | `1.Iterate(x => x * 2).Take(10)` — endless sequences |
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
| Deconstruction | `var (first, second) = list;` — 2 to 5 items, works on arrays (`text.Split(',')`); extra items are ignored |

### Dictionary Extensions

| Method | Example |
|--------|---------|
| `GetOrDefault` | `settings.GetOrDefault("theme")` |
| `GetOrAdd` | `cache.GetOrAdd(key, k => Load(k))` (thread-safe on `ConcurrentDictionary`) |
| `TryGetValue<T>` | `values.TryGetValue("count", out int count)` |
| `ToObject<T>` | `new Dictionary<string, object?> { ["Age"] = "42" }.ToObject<Person>()` |
| `ToQueryString` | `params.ToQueryString()` → `q=a%26b&page=2` |
| `Merge` | `defaults.Merge(overrides)` (overrides win), or `a.Merge(b, (key, x, y) => x + y)` |
| `Invert` | `{ "JO": "Jordan" }` → `{ "Jordan": "JO" }` |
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
| `CompareProperties` | `before.CompareProperties(after)` → `[Email: "a@x.com" -> "b@x.com", Address.City: ...]` — an audit log in one line |
| `DeepClone` | `order.DeepClone()` — full copy via System.Text.Json (records, fields, private setters, get-only collections; cycles throw) |
| `MapTo<T>` | `order.MapTo<OrderDto>()` — same-name properties, type conversion, nested objects, lists, arrays and sets; graphs with back-references keep their shape; fills records' `init` properties; never writes private setters |
| `UpdateFrom` | `customer.UpdateFrom(patchRequest)` — PATCH: `null` values skipped, nested objects updated in place; give the DTO nullable properties (`bool?`) and only the fields a client may change |
| `ToSafeJson` | JSON for logs with secrets masked (`Password`, `ApiToken`, `cvv`, `ConnectionString`, ...): `user.ToSafeJson("Salary")` |
| `Pipe` / `Tap` | `input.Pipe(Parse).Tap(Log).Pipe(Score)` — read calls left to right |

### Function Extensions

C# cannot call a method directly on a lambda or method name, so assign it to a delegate first:
`Func<string, Config> load = LoadConfig;`

| Method | Example |
|--------|---------|
| `Memoize` | `Func<string, Config> cached = load.Memoize();` — computes each argument once (1 or 2 arguments, thread-safe) |
| `MemoizeAsync` | `Func<string, Task<Config>> load = LoadAsync; var cached = load.MemoizeAsync(5.Minutes());` — shared in-flight calls, failures not cached, time-to-live counted from completion, expired entries swept |
| `Debounce` | `Action save = SaveDraft; Action onKeystroke = save.Debounce(500.Milliseconds());` — runs once after calls stop |
| `Throttle` | `Action refresh = Refresh; Action onScroll = refresh.Throttle(1.Seconds());` — at most once per second, last call never lost |

### IO, Process & Culture Extensions

| Method | Example |
|--------|---------|
| `foreach` / `await foreach` over a `TextReader` | `await foreach (string line in File.OpenText(path)) { ... }` — lazy, line by line |
| `await process` | `int exitCode = await Process.Start("dotnet", "build");` |
| `WaitForExitCodeAsync` | `await process.WaitForExitCodeAsync(cancellationToken)` |
| `ReadAllTextAsync` / `ToByteArrayAsync` | `string body = await Request.Body.ReadAllTextAsync();` — the stream stays open |
| `Append` / `WithQuery` | `apiBase.Append("users", id).WithQuery(new { page = 2 })` — every segment and value is encoded; null, empty, `.` and `..` segments throw, as do values with no meaningful text form (anonymous objects, key/value pairs); collections expand into several segments; `Append()` with no segments returns the URL unchanged; `WithQuery` takes an object, a dictionary or key/value pairs and replaces parameters with the same name |
| `Use` | `using (CultureInfo.GetCultureInfo("ar-JO").Use()) { ... }` — switches culture and UI culture, restores on dispose |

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
| `ToShortId` | `guid.ToShortId()` → 22-character URL-safe id instead of 36 characters |
| `GetFriendlyName` | `typeof(Dictionary<string, List<int>>).GetFriendlyName()` → `"Dictionary<string, List<int>>"` |
| `ToHex` / `ToBase64Url` (byte[]) | `hash.ToHex()` → lower-case hex |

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
| `To` | `foreach (DateTime day in start.Date.To(end.Date))`, or with a step: `start.To(end, 30.Minutes())` |
| `Quarter` / `WeekOfYear` | `date.Quarter()` → 1–4; `date.WeekOfYear()` → ISO 8601 week |
| `Next` / `Previous` | `today.Next(DayOfWeek.Friday)` — always strictly after/before |
| `ToHumanString` | `span.ToHumanString()` → `"1 day, 2 hours, 30 minutes"`; `ToHumanString(2)` keeps the 2 largest units |

### Number & Comparable Extensions

| Method | Example |
|--------|---------|
| `ToOrdinal` | `21.ToOrdinal()` → `"21st"` |
| `ToFileSize` | `bytes.Length.ToFileSize()` → `"3.3 MB"` (int and long) |
| `ToWords` | `1_000_001.ToWords()` → `"one million one"` |
| `ToCompactString` | `1_250_000.ToCompactString()` → `"1.3M"` |
| `ToRoman` | `1994.ToRoman()` → `"MCMXCIV"` |
| `IsBetween` | `age.IsBetween(18, 65)` |
| `Clamp` | `150.Clamp(0, 100)` → `100` |
| `RoundTo` | `19.97m.RoundTo(0.05m)` → `19.95`, `17.RoundTo(6)` → `18` (decimal, double, int, long) |
| `Overlaps` / `Includes` | `(start, end).Overlaps((otherStart, otherEnd))`, `(9, 17).Includes(hour)` — half-open ranges on tuples |
| Range `foreach` | `foreach (int i in 0..10)` (end is exclusive) |
| `Step` | `(0..100).Step(5)`, or counting down: `(10..0).Step(-3)` → `10, 7, 4, 1` |
| LINQ on ranges | `from i in 0..10 where i % 2 == 0 select i * i`, `from x in 0..3 from y in 0..3 select (x, y)` |
| `AsEnumerable` | `(1..6).AsEnumerable().Sum()` → any LINQ method |

### Task Extensions

| Method | Example |
|--------|---------|
| `await (t1, t2, ...)` | `var (a, b) = await (GetAAsync(), GetBAsync());` — 2 to 5 tasks |
| `await tasks` | `int[] sizes = await files.Select(GetSizeAsync);` — any sequence of tasks |
| `await timeSpan` | `await 500.Milliseconds();` |
| `await waitHandle` | `await readyEvent;` — ManualResetEvent, AutoResetEvent or Semaphore, without blocking a thread (a `Mutex` is rejected: use `SemaphoreSlim.LockAsync`) |
| `WhenAllSettled` | `await uploads.WhenAllSettled()` → one `TaskOutcome<T>` per task (value or error), never throws |
| `await cancellationToken` | `await stoppingToken;` — completes (without throwing) when cancellation is requested |
| `LockAsync` / `Lock` | `using (await _semaphore.LockAsync()) { ... }` |
| `Retry.ExecuteAsync` | `await Retry.ExecuteAsync(() => SendAsync(), maxAttempts: 3, initialDelay: 200.Milliseconds())` — exponential backoff, optional `shouldRetry` filter |
| `WithTimeout` | `await SendAsync().WithTimeout(5.Seconds());` → `TimeoutException` if slow |
| `Timed` | `var (result, elapsed) = await QueryAsync().Timed();` |
| `FirstSuccessful` | `await mirrors.Select(DownloadAsync).FirstSuccessful()` — first success wins; `AggregateException` if all fail |
| `WithFallback` | `await GetPriceAsync().WithFallback(0m, 2.Seconds(), ex => logger.LogWarning(ex, "Slow"))` |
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
