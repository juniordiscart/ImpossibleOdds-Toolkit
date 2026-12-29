# Addressables

Namespace and assembly: `ImpossibleOdds.Addressables`. Editor utilities are in `ImpossibleOdds.Editor.Addressables`. An `.asmdef` that uses it needs `ImpossibleOdds.Addressables`, plus Unity's `Unity.Addressables` and `Unity.ResourceManager` for the Addressables types it exposes.

**These assemblies only compile when the `com.unity.addressables` package, version 1.18 or newer, is installed.** They define `UNITY_ADDRESSABLES` through a version define and are left out without it. If the types are missing, install the package rather than writing your own.

The module wraps Addressables' `AsyncOperationHandle`s in loading handles. Each one bundles progress, completion and result, and releases the asset when disposed.

## Contents

- Loading handles
- Waiting
- Releasing
- ComponentReference
- Editor utilities
- Pitfalls

## Loading handles

| Handle | Loads | Result |
|---|---|---|
| `AssetLoadingHandle<T>` | One asset of type `T` | `Result` (`T`) |
| `GameObjectLoadingHandle` | One prefab | `GameObject` (same as `Result`) |
| `ComponentLoadingHandle<T>` | One prefab, then its component `T` | `GameObject`, and `Component` (`T`) |
| `MultiAssetLoadingHandle<T>` | All assets of type `T` matching keys | `Result` (`IList<T>`) |
| `MultiGameObjectLoadingHandle` | All prefabs matching keys | `GameObjects` (`IList<GameObject>`) |
| `MultiComponentLoadingHandle<T>` | All prefabs matching keys, then their component `T` | `GameObjects`, and `Components` (`IList<T>`) |
| `GenericLoadingHandle<T>` | Wraps any existing `AsyncOperationHandle<T>` | `Result` |

Loading starts in the constructor. Single-asset handles take an address (`string`), an `IResourceLocation`, an asset reference (`AssetReferenceT<T>` for `AssetLoadingHandle<T>`, `AssetReferenceGameObject` for the game object and component handles), or an existing `AsyncOperationHandle<T>`. **A wrapped operation is owned by the handle from then on**: don't release it yourself.

```cs
AssetLoadingHandle<Texture2D> background = new AssetLoadingHandle<Texture2D>("Textures/Background");
GameObjectLoadingHandle enemyPrefab = new GameObjectLoadingHandle(enemyReference);	// AssetReferenceGameObject
ComponentLoadingHandle<EnemyController> enemy = new ComponentLoadingHandle<EnemyController>("Prefabs/Enemy");
```

Multi-asset handles take one key (address or label), or several keys with an `Addressables.MergeMode` (`Union` by default; `Intersection` for "has all labels"). They first load the resource locations for the keys, filtered on the requested type, and then the assets:

```cs
MultiAssetLoadingHandle<Material> materials = new MultiAssetLoadingHandle<Material>("Environment");
MultiComponentLoadingHandle<EnemyController> forestEnemies = new MultiComponentLoadingHandle<EnemyController>(
	new List<string> { "Enemy", "Forest" }, Addressables.MergeMode.Intersection);
```

Every handle implements `IAddressablesLoadingHandle`:

- `IsDone`: finished, successfully or not. Also `true` once disposed.
- `IsSuccess`: finished successfully. Always `false` once disposed.
- `Progress`: from 0 to 1.
- `Result`: the asset(s), or `null`/`default` until loading succeeds.
- `Task`, `WaitForCompletion()`, `onCompleted`: see below.
- `IsDisposed`, `Dispose()`.

The underlying operations stay reachable through `LoadingHandle` (single-asset handles) and `ResourceLocationLoadingHandle`/`AssetsLoadingHandle` (multi-asset handles). Don't release those yourself.

- A `GameObject` result is the **prefab asset**, not a scene instance: `Instantiate` it.
- `ComponentLoadingHandle<T>.Component` is `null` when the prefab has no `T`. Multi-component handles skip prefabs without `T`, so the indices of `Components` don't line up with `GameObjects`.
- A handle created from an asset reference loads by the reference's key. It doesn't set the reference's own `Asset`/`OperationHandle`, and several handles can be made from one reference.

## Waiting

Pick whichever suits the calling code:

```cs
// Coroutine: every handle is an IEnumerator.
private IEnumerator LoadLevel()
{
	AssetLoadingHandle<LevelData> handle = new AssetLoadingHandle<LevelData>("Levels/Level01");
	yield return handle;

	if (handle.IsSuccess)
	{
		Build(handle.Result);
	}
}

// async/await: Task completes with the result, or null when loading failed.
// Keep the handle: the asset is released when it's disposed.
levelHandle = new AssetLoadingHandle<LevelData>("Levels/Level01");
LevelData level = await levelHandle.Task;

// Event: each handle passes itself as its own type, so its specific members are available.
ComponentLoadingHandle<EnemyController> enemy = new ComponentLoadingHandle<EnemyController>("Prefabs/Enemy");
enemy.onCompleted += h =>
{
	if (h.IsSuccess)
	{
		Instantiate(h.Component);
	}
};

// Blocking: returns the result right away if already done.
EnemyController prefab = enemy.WaitForCompletion();	// The component, for a ComponentLoadingHandle.
```

- `onCompleted` is invoked once, for success and failure alike. Check `IsSuccess`.
- `Task` is **cancelled** when the handle is disposed before loading finishes, so `await` then throws a `TaskCanceledException`.
- `WaitForCompletion` calls Addressables' own `WaitForCompletion`, with its limits: it isn't supported on WebGL, and it stalls the main thread while loading.
- If the resource locations of a multi-asset handle fail to load, the handle finishes without success. Addressables reports the error itself.

## Releasing

Assets stay loaded until their handle is disposed:

```cs
private GameObjectLoadingHandle enemyHandle;

private void Awake()
{
	enemyHandle = new GameObjectLoadingHandle("Prefabs/Enemy");
}

private void OnDestroy()
{
	enemyHandle?.Dispose();
}
```

- After `Dispose`, don't use the result anymore: Addressables may unload it.
- Disposing while still loading finishes the handle right away, so a waiting coroutine continues. The operation is released as soon as it finishes, and `onCompleted` isn't invoked. A multi-asset handle disposed before its locations load never starts loading the assets.
- Disposing twice is harmless.
- **Keep the handle alive as long as instances of a loaded prefab exist.** `Object.Instantiate` doesn't add a reference, so disposing the handle can unload the bundle under live instances, leaving missing materials and meshes.

## ComponentReference

`ComponentReference<T>` is an `AssetReferenceGameObject` that only accepts prefabs with a component `T`, so the inspector refuses other prefabs. In the editor, its `editorAsset` returns the component. Load it with a `ComponentLoadingHandle<T>`:

```cs
public class EnemySpawner : MonoBehaviour
{
	[SerializeField]
	private ComponentReference<EnemyController> enemyReference;
	private ComponentLoadingHandle<EnemyController> enemyHandle;

	private IEnumerator Start()
	{
		enemyHandle = new ComponentLoadingHandle<EnemyController>(enemyReference);
		yield return enemyHandle;

		if (enemyHandle.IsSuccess)
		{
			Instantiate(enemyHandle.Component);
		}
	}

	private void OnDestroy()
	{
		enemyHandle?.Dispose();
	}
}
```

## Editor utilities

Extension methods on `AddressableAssetSettings`, in editor code only (`using ImpossibleOdds.Editor.Addressables;`):

- `IsAssetAddressable(asset)`: is the asset registered with Addressables?
- `FindAssetEntry(asset)`: its `AddressableAssetEntry`, or `null`.
- `FindAssetGroup(asset)`: its `AddressableAssetGroup`, or `null`.

```cs
AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
if (settings.IsAssetAddressable(prefab))
{
	Debug.Log($"{prefab.name} is in group '{settings.FindAssetGroup(prefab).Name}'.");
}
```

## Pitfalls

- Never disposing handles: the assets stay in memory for the rest of the session.
- Disposing a prefab's handle while its instances are still in the scene.
- Releasing an `AsyncOperationHandle` yourself after wrapping it in a loading handle: it gets released twice.
- Using `Result` without checking `IsSuccess`: it's `null` after a failure or once disposed.
- Awaiting `Task` on a handle that may be disposed first, without handling `TaskCanceledException`.
- Calling `WaitForCompletion` in WebGL builds.
- Matching `Components[i]` to `GameObjects[i]` on a multi-component handle.
