# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [2.0.0] - Unreleased

A major release: every known bug fixed, no third-party dependencies, nullable annotations everywhere, and a set of new extensions. It contains breaking changes — read **Upgrading from 1.x** below.

### Added

- **Await a tuple of tasks**: `var (user, orders) = await (GetUserAsync(), GetOrdersAsync());` runs them concurrently (2–5 tasks, with or without results).
- **`foreach` over ranges**: `foreach (int i in 0..10)`.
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

- Source reorganized into topic folders (`Strings`, `Collections`, `Objects`, `Types`, `Numbers`, `Time`, `Tasks`, `Exceptions`). Public class names did not change, including the historically misspelled `StringExtentions` and `EnumerableExtenstions`.
- Nullable reference types, XML docs on every public member, SourceLink, deterministic builds and symbol packages (`.snupkg`).
- Strict build: warnings are errors and code style is enforced (`.editorconfig`).
- Central package management (`Directory.Packages.props`) and a repository `nuget.config` pinned to nuget.org.
- Test suite covering every public method, run on .NET 8 (netstandard2.1 build) and .NET 10.
- CI on Ubuntu and Windows. Publishing creates the git tag and GitHub release with notes from this file, and is skipped when the version already has a tag. CodeQL actions updated to v3.

## [1.0.0]

- Initial release.
