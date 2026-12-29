# Core Utilities

Namespace `ImpossibleOdds`, assembly `ImpossibleOdds.Core`. Every other toolkit module depends on it.

## Contents

- Logging
- Value checks
- Delegates and events
- Enum display names
- Collection extensions
- Script execution order

## Logging

```cs
Log.Info($"Loaded {count} items.");
Log.Warning(this, $"{name} has no target assigned.");	// Context object first: clicking the message selects it.
Log.Error(this, $"Save failed for slot {slot}.");
Log.Exception(this, exception);
```

- `Log.Info`, `Log.Warning` and `Log.Error` are compiled out when their level is disabled in _Project Settings > Impossible Odds_ (set per editor/player and build target group). The whole call disappears, including its arguments: **never put work with side effects inside a log call.**
- Because of that, string interpolation costs nothing when the level is off. The `{0}`-style format overloads were removed in 2.0.
- `Log.Exception` is always logged.
- If a user expects a log message that never shows up, check whether its level is disabled on that settings page.

## Value checks

```cs
public Inventory(IItemDatabase database, string ownerId)
{
	this.database = database.ThrowIfNull(nameof(database));	// ArgumentNullException
	this.ownerId = ownerId.ThrowIfNullOrWhitespace(nameof(ownerId));	// ArgumentNullException or ArgumentException
}
```

`ThrowIfNull`, `ThrowIfNullOrEmpty` and `ThrowIfNullOrWhitespace` return the checked value. The `LogErrorIfNull`, `LogErrorIfNullOrEmpty` and `LogErrorIfNullOrWhitespace` variants log instead, and return `true` when they logged:

```cs
if (target.LogErrorIfNull(nameof(target)) || label.LogErrorIfNullOrEmpty(nameof(label)))
{
	return;
}
```

Also: `myString.IsNullOrEmpty()`, `myString.IsNullOrWhiteSpace()`, `myList.IsNullOrEmpty()` (also for arrays, collections, `HashSet<T>`, `Stack<T>`), `myDisposable.DisposeIfNotNull()`.

Toolkit exceptions derive from `ImpossibleOddsException` and take an interpolated message, optionally with an inner exception.

## Delegates and events

`InvokeIfNotNull` replaces the null check before invoking, for `Action`, `Func` (returns `default` when null), `UnityAction` and `UnityEvent`, with up to four parameters:

```cs
public event Action<string, int> onScoreChanged;

private void SetScore(string player, int score)
{
	onScoreChanged.InvokeIfNotNull(player, score);
}
```

`PurgeDelegatesOf` removes all of one object's methods from the delegate fields of another object:

```cs
private void OnDestroy()
{
	gameEvents.PurgeDelegatesOf(this);	// Removes this object's methods from every delegate field of gameEvents.
	typeof(GlobalEvents).PurgeDelegatesOf(this);	// Static delegates declared on exactly GlobalEvents.
}
```

- **Lambdas, anonymous methods and local functions are never removed**, even when they capture the target. If you subscribe with a lambda, keep the delegate in a field and unsubscribe it yourself.
- An instance source is scanned including its base classes. A `Type` source only covers static fields declared on that exact type, not its base types. Subscribing to a static event through a derived type ends up on the base type's field, so purge the base type.
- `UnityEvent` listeners aren't touched. Events with custom `add`/`remove` are only covered when they store their handlers in a delegate field.

## Enum display names

```cs
public enum GameMode
{
	[DisplayName(Name = "Time Trial", LocalizationKey = "modes/time_trial")]
	TimeTrial,
	Race	// No attribute: DisplayName() returns "Race".
}

string label = GameMode.TimeTrial.DisplayName();
string key = GameMode.TimeTrial.LocalizationKey();	// string.Empty when not set.
```

This is `ImpossibleOdds.DisplayNameAttribute`, not `System.ComponentModel.DisplayNameAttribute`. If both namespaces are imported, qualify it. Enum members that share an underlying value can't be told apart.

## Collection extensions

- `list.SortedInsert(value)` inserts into an already sorted list. It needs `IComparable<T>`, or pass a `Comparison<T>`.
- `list.Shuffle()` uses `UnityEngine.Random`. Pass a `System.Random` for a reproducible order.
- `list.Swap(i, j)`.
- `list.TryFind(predicate, out value)` and `TryFindIndex`.

## Script execution order

Attributes on `MonoBehaviour` classes. The editor applies them to Unity's script execution order after each recompile:

```cs
[ExecuteAt(-100)]	// Always gets exactly this value.
public class GameBootstrap : MonoBehaviour
{ }

[ExecuteAfter(typeof(GameBootstrap))]
public class LevelController : MonoBehaviour
{ }

[ExecuteBefore(typeof(LevelController), typeof(HudController))]
public class InputReader : MonoBehaviour
{ }
```

- A script with `ExecuteAt` keeps that value. Others keep their current value while it satisfies their rules, otherwise they move by the smallest amount needed.
- `ExecuteBefore`/`ExecuteAfter` on a script with `ExecuteAt` still apply. They're checked against the fixed value and move the other scripts around it.
- Attributes are inherited by subclasses. A rule's *target* matches only that exact class, not its subclasses: `[ExecuteAfter(typeof(Base))]` says nothing about `Derived`. List the subclasses explicitly when they matter.
- Cycles and unsatisfiable rules (e.g. `[ExecuteAt(10)]` that must run before `[ExecuteAt(5)]`) log an error naming the scripts, and change nothing until fixed.
- Targets Unity can't order are ignored with a warning, and the script's other rules still apply: abstract classes, non-`MonoBehaviour` types, the script itself, and classes whose file name doesn't match the class name.
- Prefer these attributes over Unity's `[DefaultExecutionOrder]` or the Project Settings panel in projects that use the toolkit, so the reason for each order lives in the code.
