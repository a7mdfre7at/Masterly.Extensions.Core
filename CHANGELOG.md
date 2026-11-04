# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [2.0.0] - Unreleased

A major release: every known bug fixed, no third-party dependencies, nullable annotations everywhere, and a set of new extensions. It contains breaking changes — read **Upgrading from 1.x** below.

### Added

- **Await a tuple of tasks**: `var (user, orders) = await (GetUserAsync(), GetOrdersAsync());` runs them concurrently (2–5 tasks, with or without results).
- **Await more things**: a sequence of tasks (`string[] pages = await urls.Select(FetchAsync);`), a `TimeSpan` (`await 2.Seconds();`) and a `CancellationToken` (`await stoppingToken;`).
- **Async lock**: `using (await semaphore.LockAsync()) { ... }` (and a blocking `Lock()`).
- **Bounded parallelism**: `await items.SelectAsync(ProcessAsync, maxConcurrency: 4)` keeps input order and stops starting work after the first failure.
- **Retry with backoff**: `await Retry.ExecuteAsync(() => api.GetAsync(), maxAttempts: 3, initialDelay: 200.Milliseconds())`, with an optional `shouldRetry` filter and cancellation.
- **`Timed()`**: `var (result, elapsed) = await QueryAsync().Timed();`.
- **`foreach` over ranges**: `foreach (int i in 0..10)`, plus `Step` (including counting down), `AsEnumerable`, and LINQ query syntax: `from i in 0..10 where i % 2 == 0 select i * i`.
- **Deconstruction of lists and arrays**: `var (name, domain) = email.Split('@');` (2–5 items).
- **Date ranges**: `foreach (DateTime day in start.To(end))`, or `start.To(end, 30.Minutes())`.
- **C# 14 extension members** over BCL types: the properties `text.IsBlank` and `guid.IsEmpty`, the static members `Guid.NewShortId()`, `TimeSpan.FromWeeks(2)`, `DateTime.FromUnixTimeSeconds(...)` / `FromUnixTimeMilliseconds(...)`, and the operators `"ab" * 3` and `defaults + overrides` (dictionary merge). They compile to static methods; the new syntax needs a C# 14 compiler, older compilers keep using the classic extension methods.
- **Collection initializers everywhere**: `new Stack<T> { .. }`, `new Queue<T> { .. }`, `new LinkedList<T> { .. }`, `new ConcurrentQueue<T> { .. }`, `new ConcurrentStack<T> { .. }`, tuple entries `new Dictionary<string, int> { ("a", 1) }`, and a spread `new List<int> { 1, otherList }`.
- **Deconstruction of groupings, dates and durations**: `foreach (var (key, items) in source.GroupBy(...))`, `var (year, month, day) = date;`, `var (y, m, d, hour, minute, second) = moment;`, `var (hours, minutes, seconds) = elapsed;`, `var (days, hours, minutes, seconds) = elapsed;`.
- **Await a `Lazy<Task<T>>`**: `Config config = await lazyConfig;` starts the task on the first await (async lazy).
- **Periodic timers**: `await foreach (long tick in 5.Seconds()) { ... }` ticks forever (`break` to stop); `5.Seconds().Every(stoppingToken)` ends quietly on cancellation (`PeriodicTimer` on .NET 6+, no drift).
- **Task chaining**: `await LoadAsync().Then(Parse).Catch<ParseException, Config>(ex => Config.Default)` — `Then` maps or continues a task (async steps are flattened), `Catch<TException, T>` recovers from one exception type; failures propagate unwrapped.
- **`InCompletionOrder`**: `foreach (Task<T> next in tasks.InCompletionOrder()) { T result = await next; }` processes results as they arrive.
- **Functions**: `Memoize` (1 or 2 arguments, thread-safe), `Debounce`, `Pipe`, `Tap`.
- **Object auditing and copying**: `CompareProperties` lists changed properties with dotted paths for nested objects (`Address.City: "Amman" -> "Irbid"`); `DeepClone` copies through System.Text.Json.
- **Templates**: `"Hi {Name}, you owe {Balance:C}".FormatWith(user)`.
- **More sequence helpers**: `Scan`, `Window`, `DistinctUntilChanged`, `CartesianProduct`, and `ToCsv` (RFC 4180, with protection against CSV formula injection).
- **APIs**: `ToPage(pageNumber, pageSize)` returning `Page<T>` (also on `IQueryable`; huge page numbers return an empty page), `SortBy("name desc, -age")` with an optional allow-list of sortable properties (only comparable properties, null-safe nested paths, no property listing in error messages), and `Uri.Append(...)` / `WithQuery(...)` with full encoding (null, empty and dot segments are rejected, as are values without a meaningful text form; collections expand into segments; IDs such as numbers, Guids, `Version` or types with their own `ToString()` are accepted; `WithQuery` accepts objects, dictionaries and key/value pairs, and replaces same-name parameters).
- **Mapping**: `MapTo<T>()` (conversion, nested objects, lists, arrays, sets, structs, records with `init` properties, graphs with cycles or back-references; nested copies share no collections with the source; private setters are never written) and `UpdateFrom(source)` with PATCH semantics (nulls skipped, nested objects of the same kind updated in place, `init` and private setters on existing objects never written).
- **Security**: `ToHmacSha256` / `VerifyHmacSha256` (constant-time), `ToHex` / `FromHex`, `ToBase64Url` / `FromBase64Url` (strict alphabet), and `IsValidEmail`, `IsValidUrl` (rejects white space, control characters and invisible formatting characters anywhere — including bidi overrides and hidden tag-character payloads — while still accepting international domain names, emoji ZWJ sequences and subdivision flags), `IsValidIban` (ASCII only, mod-97), `IsValidJson`.
- **Parsing and ranges**: `"42".TryParse<int>()` returns `null` instead of throwing (invariant culture, no thousands separators or hex, defined enum members only, results independent of the server time zone); `(start, end).Overlaps(...)` and `Includes(...)` on half-open tuple ranges.
- **Text**: `DiffLines` (line diff that shows trailing-space changes), `PrettyJson` / `MinifyJson` (HTML-sensitive characters stay escaped), `TruncateWords`, HTML-safe `Highlight`, and `ExtractWith` now uses a linear-time matcher instead of a regular expression.
- **Async**: `await waitHandle` (a `Mutex` is rejected), `WhenAllSettled()` with `TaskOutcome<T>`, `MemoizeAsync(timeToLive)` (time-to-live counted from completion, expired entries swept), `Stream.ReadAllTextAsync()` / `ToByteArrayAsync()` (cancellation honored on every target).
- **Odds and ends**: `Type.GetFriendlyName()` (long tuples, jagged arrays, `ref` and pointer types), `Iterate`, `RoundTo(step)` for `decimal`, `double`, `int` and `long`. `DateOnly` and `TimeOnly` are written in ISO 8601 in query strings and CSV.
- **Await a process**: `int exitCode = await Process.Start("git", "pull");`, plus `WaitForExitCodeAsync(cancellationToken)`.
- **Read text line by line with `foreach` / `await foreach`** over any `TextReader` (files, streams, strings), lazily.
- **Temporary culture**: `using (CultureInfo.GetCultureInfo("ar-JO").Use()) { ... }`.
- **See your data**: `ToTable()` (box-drawn console table), `ToMarkdownTable()`, `ToTreeString()` (prints a tree like the `tree` command).
- **Charts for consoles and logs**: `ToSparkline()` (`"▁▅▃█▂"`, for `double`/`int`/`long`/`decimal`), `ToBarChart()` (horizontal bars with eighth-of-a-cell precision, from selectors or `(label, value)` pairs, optional width), `ToHistogram(buckets)` (equal-width buckets with bounds, bars and counts), `ToTimeline()` (a text Gantt chart from `DateTime` or `TimeSpan` offsets, with compact `0ms → 1.2s` offsets from the earliest start), `ToColumns(width)` (`ls`-style column layout) and `ToBox("Title")` (a box-drawing frame around text). Output is invariant and has no trailing spaces.
- **Single-flight**: `load.SingleFlight()` (and a keyed `fetch.SingleFlight()`) makes concurrent calls share one in-flight task; nothing is cached once it completes, and a failed run is not reused.
- **Latest-wins calls**: `search.Latest()` cancels the previous in-flight call whenever a new one starts (linked with the caller's token) — search-as-you-type without stale results.
- **Await a `SemaphoreSlim`** (`using (await _lock) { ... }`, the same release-once handle as `LockAsync()`) and **await an `IAsyncEnumerable<T>`** (`List<T> all = await stream;`).
- **Fuzzy lookups**: `"pendng".ToClosestEnum<Status>()` → `Status.Pending` (member names or `[Description]` text), `settings.GetClosestKey("tmeout")` → `"timeout"` and `settings.GetClosest("tmeout")` → its value; an exact key wins without scoring. All use the same scoring as `ClosestMatch`.
- **Object identity and patching**: `ToCanonicalJson()` (property names sorted ordinally at every depth), `ContentHash()` (lower-case hex SHA-256 of the canonical JSON: a content-based fingerprint/ETag for any object graph) and `ApplyTo()` (replays a `CompareProperties` result onto another object along dotted paths).
- **Natural sort**: `NaturalStringComparer` (`Ordinal`, `OrdinalIgnoreCase`; "file2" before "file10", `null` first, no overflow), `StringComparer.Natural` / `NaturalIgnoreCase` (C# 14 static extension properties), `OrderByNatural` / `OrderByNaturalDescending`.
- **Numbers as people write them**: `ToFraction()` (`0.75` → `"3/4"`, `3.14159` → `"3 16/113"`, bounded denominator) and `FromCompactString()` (`"1.3M"` → `1300000`, the reverse of `ToCompactString`).
- **Robust statistics**: `WithoutOutliers()` (Tukey's fences), `Mode()`, `LinearTrend()` (least-squares slope and intercept).
- **Parse what people type**: `"1d 2h 30m".ToTimeSpan()` and `TimeSpan.ToHumanString()`, `"10 MB".ToByteCount()`, `ExtractWith(template)` (the reverse of `FormatWith`), `ExtractEmails()`, `ExtractUrls()`, `ClosestMatch()` for "did you mean". All regular expressions use a timeout.
- **Statistics**: `Median`, `Percentile` (Excel PERCENTILE.INC) and `StandardDeviation` for `double`, `int`, `long` and `decimal` sequences; `ToCompactString()` ("1.3M"); `GroupAdjacent`.
- **Dictionaries**: `Merge` (with an optional conflict resolver) and `Invert`.
- **Safe logging**: `ToSafeJson()` masks passwords, tokens, API keys, card numbers and similar properties at any depth.
- **Resilience**: `FirstSuccessful()` for hedged requests, `WithFallback(value, timeout, onFallback)`, and `Throttle` for actions.
- **Dates and text**: `Quarter`, `WeekOfYear` (ISO 8601), `Next` / `Previous` weekday, `Wrap`, `ReverseText` (keeps emoji intact), `WordCount`, `ReadingTime`, `Compress` / `Decompress` (GZip + Base64, with a decompression size limit).
- **Text and numbers**: `Pluralize`, `ToQuantity` ("3 items"), `ToWords` ("one hundred twenty-three"), `ToRoman` / `FromRoman`, `IsValidCreditCard` (Luhn), `Guid.ToShortId` / `FromShortId` (22-character URL-safe ids). `ToFileSize` now also works on `int`, for example `bytes.Length.ToFileSize()`.
- **Fluent time**: `5.Minutes()`, `1.5.Hours()`, `2.Weeks()`, `3.Days().Before(now)`, `30.Minutes().After(now)`.
- **Dates**: `StartOfDay`, `EndOfDay`, `StartOfWeek`, `EndOfWeek`, `StartOfMonth`, `EndOfMonth`, `StartOfYear`, `EndOfYear`, `IsWeekend`, `AddBusinessDays`, `Age`, `ToRelativeTime` ("3 hours ago", "in 2 days"). None of them read the system clock.
- **Collection diffing**: `oldItems.DiffWith(newItems, x => x.Id)` returns `Added`, `Removed`, `Changed` and `Unchanged`.
- **Topological sort**: `items.TopologicalSort(x => x.Dependencies)` with a `CyclicDependencyException` that names the cycle. Uses an explicit stack, so long chains cannot overflow.
- **Sequences**: `WhereIf` (for `IEnumerable` and `IQueryable`, so EF Core still translates it), `Partition`, `Pairwise`. Comparer overloads for `MatchAny`, `MatchAll`, `AllIn`, `ContainsAll`.
- **Strings**: `SplitWords`, `ToConstantCase`, `ToTrainCase`, `ToTitleCase`, `ToSlug` (keeps non-Latin letters), `RemoveDiacritics`, `Mask`, `MaskEmail`, `Between`, `LevenshteinDistance`, `Similarity`, `ToSha256`, `FromJson<T>`, `ContainsAny`.
- **Enums**: `GetDescription()` (reads `[Description]`, handles combined flags), `GetFlags()`.
- **Exceptions**: `GetAllMessages()`, `FindInnerException<T>()` (both walk `AggregateException` branches).
- **Tasks**: `WithTimeout(...)`, `Forget(onError)`.
- **Numbers**: `ToOrdinal()` ("21st"), `ToFileSize()` ("1.5 MB"), generic `Clamp`.
- **Reflection**: `GetPropertyValue<T>`.
- **Indexing and predicates**: `WithIndex` (`foreach (var (item, index) in items.WithIndex())`), `None` / `None(predicate)`, `TakeUntil` (includes the matching item) and `SkipUntil` (starts at it).
- **Sequence merging**: `Interleave` (round-robin, shorter sequences drop out), `Flatten` (one level), `FullOuterJoin` (every row of both sides, `default` for the unmatched side, `null` keys supported).
- **Ordering checks**: `IsSorted` / `IsSortedBy`, with `IComparer` overloads.
- **Combinatorics**: `Permutations`, `Combinations(size)` and `PowerSet` (max 30 items), all lazy and yielding fresh lists.
- **Counting and joining**: `Frequencies` (by item or by key, first-seen order), `JoinWith` (invariant formatting, string or char separator), `MinMax` (single pass).
- **`WithProgress`**: `foreach (var (file, progress) in files.WithProgress())` hands out each item with an `EnumerationProgress` snapshot (`Percent`, `Elapsed`, `EstimatedRemaining`, `IsLast`, and a `ToString()` made for status lines).
- **`InRandomOrder(Random)`**: Fisher–Yates shuffle on a copy, deterministic for a seeded `Random`.
- **Dictionaries**: `GetOrDefault(key, defaultValue)`, `Increment(key[, by])` for `int` counters, `RemoveWhere((key, value) => ...)` returning the count removed, and `AddOrUpdate` with `ConcurrentDictionary` semantics for plain dictionaries.
- **Text layout**: `Indent(count | prefix)`, `Dedent()` / `Dedent(count)`, `Center(width[, padding])`, `NormalizeWhitespace`, `TrimLines`, `Repeat` (on `string` and `char`). Line-based helpers keep the text's own `\r\n` / `\n` endings and leave blank lines empty.
- **Glob matching**: `MatchesWildcard(pattern[, ignoreCase])` with `*` and `?`, implemented iteratively (no regex, no recursion) so hostile patterns cannot blow up.
- **Counting and comparison**: `CountOccurrences(string[, StringComparison] | char)` (non-overlapping; `null` text → 0), `CommonPrefix`, `CommonSuffix`, `IsAnagramOf` (letters and digits only, case-insensitive).
- **Base64 and streams**: `ToBase64` / `FromBase64` (UTF-8 by default, or any `Encoding`; invalid input throws `FormatException`), `ToStream` (read-only `MemoryStream` positioned at 0).
- **Key/value parsing**: `ParseKeyValuePairs()` for connection-string style text (`;` and `=` by default, or custom separators): keys trimmed and case-insensitive, empty segments skipped, a segment without `=` becomes a key with an empty value, last duplicate wins.
- **Attributes on members**: `GetAttribute<T>()`, `GetAttributes<T>()` and `HasAttribute<T>()` on any `MemberInfo` (types, properties, methods, fields), and `Status.Pending.GetAttribute<DescriptionAttribute>()` on enum members.
- **Enum flags**: `IsDefined()` (understands `[Flags]` combinations), `WithFlag()`, `WithoutFlag()` and `HasAnyFlag()` (at least one bit, where `HasFlag` needs all); work with signed and `ulong`-backed enums.
- **Type shape**: `IsNullableValueType()`, `UnwrapNullable()`, `GetDefaultValue()`, `IsAnonymous()`, `IsRecord()` (record classes and record structs), `IsStatic()`, `GetGenericArgumentsOf(typeof(IRepository<>))` and `IsNumeric()` (primitives, `decimal`, `Half`, `Int128`, nullable versions).
- **Random**: `NextItem`, `NextItems` (distinct picks), `NextBool(probability)`, `NextDouble(min, max)`, `NextDecimal(min, max)`, `NextString(length[, alphabet])`, `NextEnum<T>()`, `NextDateTime`, `NextTimeSpan`, `NextGaussian` (Box–Muller), `Shuffle(IList<T>)` and `NextGuid()` — all deterministic for a seeded `Random`, none cryptographic.
- **Rounding times**: `RoundTo`, `FloorTo`, `CeilingTo` to any interval on `DateTime` (`time.RoundTo(15.Minutes())`, `Kind` kept, aligned to the clock) and on `TimeSpan` (negative durations round symmetrically).
- **Calendar helpers**: `StartOfQuarter` / `EndOfQuarter`, `IsSameDay` / `IsSameMonth` / `IsSameWeek`, `BusinessDaysUntil` (the inverse of `AddBusinessDays`), `NthWeekdayOfMonth` ("the second Tuesday") and `LastWeekdayOfMonth`.
- **Unix time**: `DateTime.ToUnixTimeSeconds()` / `ToUnixTimeMilliseconds()` (an `Unspecified` kind is treated as UTC, never the machine's zone) and `long.FromUnixTimeSeconds()` / `FromUnixTimeMilliseconds()` returning UTC.
- **Number helpers**: `IsEven` / `IsOdd`, `PercentOf` (`25.PercentOf(200)` → 12.5), `ToOrdinalWords` ("twenty-first"), `Digits` / `DigitSum`, and `Rescale` for linear re-mapping (`0.5.Rescale(0, 1, 0, 100)` → 50).
- **More functions**: `Once` (run-once `Action`, cached `Func<T>`), `Negate` and `Compose`.
- **Exception navigation**: `GetRootCause`, `GetAllExceptions` and `Rethrow` (keeps the original stack trace).
- **Disposables**: `restore.AsDisposable()` turns an `Action` into a run-once `IDisposable`; `disposables.DisposeAll()` disposes everything even when some `Dispose` calls throw.
- `DictionaryExtensions.TryGetValue<T>` is now public (it was documented but internal).

### Fixed

- `RecursiveJoin` crashed when a root's parent key was `null`. It also passed the depth instead of the sibling index to `(item, index, children)` selectors.
- `Split(size)` looped forever when `size` was 0. It now throws `ArgumentOutOfRangeException` immediately.
- `ToKebabCase` broke acronyms (`"HTMLParser"` → `"h-tMLParser"`). It now returns `"html-parser"`.
- `MatchAll` returned `true` for `[1, 1]` vs `[1, 2]`. It now compares item counts. A `null` target is now rejected with `ArgumentNullException` (it used to throw `NullReferenceException`).
- `MatchAny` and `AllIn` threw `NullReferenceException` when the target contained `null`.
- `IList.InsertRange` threw on an empty list and could not append at the end.
- `IList.GetOrAdd` never added value types (a missing `int` came back as `0` and the list was unchanged).
- `MoveItem` threw an unclear exception when nothing matched. It now returns `false`.
- `ReplaceOne(item, replaceWith)` used `Comparer<T>`, which fails for types that are not comparable. It now uses equality.
- `ToHtmlTable` did not HTML-encode values (cross-site scripting risk).
- `Dictionary.ToQueryString` did not URL-encode, and formatted numbers in the current culture (`1,5` in German).
- `GetOrAdd` validated `key` twice and never `factory`. `ToObject`, `GetPropertyValue`, `SetPropertyValue` and `TruncateWithPostfix` threw `NullReferenceException` instead of a clear error.
- `To<T>` could not convert to enums (`"1".To<DayOfWeek>()` threw `InvalidCastException`).
- String predicates swallowed every exception and returned `false`.
- `ToSentenceCase` documentation promised output it did not produce.
- `SplitToLines` only split on the current OS's line ending.

### Changed — Upgrading from 1.x

Most code keeps compiling. These are the changes that can affect you:

| Area | 1.x | 2.0 |
|------|-----|-----|
| Target frameworks | netstandard2.1, netcoreapp3.0, net5.0 | netstandard2.1, net10.0 (every .NET Core 3+ app uses the netstandard2.1 build) |
| Class names | `StringExtentions`, `EnumerableExtenstions` (misspelled) | `StringExtensions`, `EnumerableExtensions`. Extension-method calls are unaffected; static calls such as `StringExtentions.ToKebabCase(x)` must be renamed. |
| Dependencies | Ardalis.GuardClauses, JetBrains.Annotations, Newtonsoft.Json | none (System.Text.Json on netstandard2.1 only) |
| `ToJsonString` | Newtonsoft.Json | System.Text.Json. Output can differ: HTML-sensitive and non-ASCII characters are escaped, fields are not serialized, reference cycles throw. Pass `JsonSerializerOptions` to customize. |
| `ToPascalCase` / `ToCamelCase` | changed only the first character | normalize every word: `"HTTPResponse"` → `"HttpResponse"` / `"httpResponse"`, `"my_var"` → `"MyVar"` |
| `ToSentenceCase` | kept the first character's case | capitalizes the first word |
| `ToCamelCase(bool, bool)` | `handleAbbreviations` flag | obsolete — acronyms are always handled |
| `ContainsIgnoreCase(StringComparison, ...)` | — | obsolete — use `ContainsAny(comparison, ...)` |
| String predicates (`Contains`, `StartsWith`, ...) | returned `false` on any error | a `null` value to look for throws `ArgumentNullException`; a `null` string still returns `false`. All comparisons are ordinal. |
| `EqualsIgnoreCase(null, null)` | `false` | `true` |
| `Left` | `ArgumentException` when too long | `ArgumentOutOfRangeException` |
| `FirstCharToUpper("")` | threw | returns `""` |
| `ReplaceFirst` with empty search | inserted at position 0 | throws `ArgumentException` |
| `ToEnum<T>` | `where T : struct` | `where T : struct, Enum` |
| List `AddFirst`/`AddLast`/`InsertBefore`/`InsertAfter`/`Replace*` | rejected `null` items | accept `null` items |
| `MoveItem` | `void`, on `List<T>` | returns `bool`, on `IList<T>` |
| `ToObject<T>` | `IDictionary<string, object>`; empty threw; unknown key → crash | `IDictionary<string, object?>`; empty allowed; unknown keys ignored; values converted to the property type |
| `Dictionary.ToQueryString` | empty threw; no encoding; current culture; `DateTime` as `MM/dd/yyyy HH:mm:ss` | empty → `""`; percent-encoded; invariant culture; ISO 8601 dates |
| `NameValueCollection.ToQueryString` | spaces as `+` | spaces as `%20`; the pairs overload accepts any `IEnumerable<KeyValuePair<string, string?>>` |
| `object.ToQueryString` | `separator` joined arrays into one escaped value | `collectionSeparator`: `null` repeats the key (`Ids=1&Ids=2`), otherwise joins; nested objects use `Parent.Child`; lists of objects use `Items[0].Name` |
| `Is(obj, type)` | exact type match | also true for derived types (same rule as `Is<T>`) |
| `IsNumber(null)` | threw | `false` |
| `IsIn` / `If` | rejected a `null` receiver | accept it |
| `GetPropertyValue` / `SetPropertyValue` | `NullReferenceException` for unknown names | `ArgumentException` (also for read-only properties) |
| `IsComplex` | `DateTimeOffset`, `TimeSpan`, `Uri` were complex | they are simple values, as are `DateOnly` / `TimeOnly` |
| Invalid arguments | mix of exception types | consistently `ArgumentNullException` / `ArgumentOutOfRangeException` with the right parameter name |

### Project

- Source reorganized into topic folders (`Strings`, `Collections`, `Objects`, `Types`, `Numbers`, `Time`, `Tasks`, `Exceptions`). The misspelled 1.x class names `StringExtentions` and `EnumerableExtenstions` are now `StringExtensions` and `EnumerableExtensions` (see **Upgrading from 1.x**).
- Nullable reference types, XML docs on every public member, SourceLink, deterministic builds and symbol packages (`.snupkg`).
- The .NET 10 build is trim- and Native AOT-compatible (`IsAotCompatible`). Reflection- and JSON-based members are annotated with `[RequiresUnreferencedCode]` / `[RequiresDynamicCode]`, members that reflect over `typeof(T)` annotate `T` with `[DynamicallyAccessedMembers]`, and the trim analyzers run as part of the build. `Memoize` no longer uses `Lazy<T>` and `GetFlags` no longer needs runtime code generation.
- A BenchmarkDotNet project (`benchmarks/`) for the hot-path string, sequence and object helpers.
- A documentation site at https://a7mdfre7at.github.io/Masterly.Extensions.Core/ (Docusaurus, in `website/`): about 40 guide pages whose C# examples are compiled and run against the library, real-world recipes, a generated API reference, local search, and light and dark themes. Deployed to GitHub Pages by `.github/workflows/docs.yml`.
- A new logo, NuGet package icon (`repo_image.png`), README banner and social card, in the Masterly family style (sources and palette in `website/branding/`).
- Strict build: warnings are errors and code style is enforced (`.editorconfig`).
- Central package management (`Directory.Packages.props`) and a repository `nuget.config` pinned to nuget.org.
- Test suite covering every public method, run on .NET 8 (netstandard2.1 build) and .NET 10.
- CI on Ubuntu and Windows. Publishing creates the git tag and GitHub release with notes from this file, and is skipped when the version already has a tag. CodeQL actions updated to v3.

## [1.0.0]

- Initial release.
