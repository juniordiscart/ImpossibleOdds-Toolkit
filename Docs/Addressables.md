# ![Impossible Odds Logo][Logo] C# Toolkit - Addressables

All functionality described in this section can be found in the `ImpossibleOdds.Addressables` namespace. The editor utilities are found in the `ImpossibleOdds.Editor.Addressables` namespace.

Unity's Addressables package hands you an `AsyncOperationHandle` for every load, and it's up to you to track its state and release it again when you're done with the asset. This part of the toolkit wraps those operations in loading handles that bundle the progress, completion and result of a load in a single object, and release the asset when you dispose of them. A quick summary of what you can expect to find in here:

* Loading handles for single assets, game objects and components on game objects.
* Loading handles for multiple assets, game objects and components at once.
* A `ComponentReference<T>` asset reference that only accepts game objects with a specific component on them.
* Editor extensions to check whether an asset is addressable and in which group it is placed.

## Requirements

This feature requires Unity's [Addressables][AddressablesPackage] package (`com.unity.addressables`), version 1.18 or newer. Both the runtime assembly (`ImpossibleOdds.Addressables`) and the editor assembly (`ImpossibleOdds.Editor.Addressables`) define the `UNITY_ADDRESSABLES` symbol through a version define when that package is installed, and only compile when that symbol is defined. Without the package, or with an older version of it, these assemblies are simply left out of your project and nothing in this section is available.

## Loading Handles

Every loading handle implements the `IAddressablesLoadingHandle` interface, which provides:

* `IsDone`: whether the loading operation has finished. Also `true` once the handle is disposed of.
* `IsSuccess`: whether the loading operation has finished successfully. Always `false` once the handle is disposed of.
* `Progress`: the normalized loading progress.
* `Result`: the loaded asset(s), or `null` as long as loading hasn't succeeded.
* `Task`: a task to `await` the loading operation.
* `WaitForCompletion`: blocks until the loading operation has finished and returns the result.
* `onCompleted`: an event invoked once when the loading operation has finished, whether it succeeded or not.
* `IsDisposed` and `Dispose`: releases the loaded asset(s) through Addressables.

The typed `IAddressablesLoadingHandle<TObject>` and `IMultiAddressablesLoadingHandle<TObject>` interfaces provide typed versions of the `Result`, `Task`, `WaitForCompletion` and `onCompleted` members.

The following loading handles are available:

| Handle | Loads | Result |
| ------ | ----- | ------ |
| `AssetLoadingHandle<T>` | A single asset of type `T`, e.g. a `Texture2D` or `ScriptableObject`. | `T` |
| `GameObjectLoadingHandle` | A single game object. | `GameObject` |
| `ComponentLoadingHandle<T>` | A single game object, from which the component of type `T` is retrieved. | `GameObject`, and `T` through `Component` |
| `MultiAssetLoadingHandle<T>` | All assets of type `T` matching a set of keys. | `IList<T>` |
| `MultiGameObjectLoadingHandle` | All game objects matching a set of keys. | `IList<GameObject>` |
| `MultiComponentLoadingHandle<T>` | All game objects matching a set of keys, from which the components of type `T` are retrieved. | `IList<GameObject>`, and `IList<T>` through `Components` |

For other kinds of results, the `GenericLoadingHandle<T>` wraps any existing `AsyncOperationHandle<T>`. A handle that wraps an existing operation takes over ownership of it, and releases it when it's disposed of.

### Single Assets

A single asset can be loaded by its address, an asset reference, an `IResourceLocation` or by wrapping a loading operation that's already in progress.

```cs
// Load by address.
AssetLoadingHandle<Texture2D> textureHandle = new AssetLoadingHandle<Texture2D>("Textures/Background");

// Load using an asset reference.
[SerializeField]
private AssetReferenceT<AudioClip> musicReference;

AssetLoadingHandle<AudioClip> musicHandle = new AssetLoadingHandle<AudioClip>(musicReference);
```

**Note**: a handle created from an asset reference loads the asset using the reference's runtime key, i.e. its GUID and sub-object name, and doesn't load it through the asset reference itself. The reference's own `Asset` and `OperationHandle` aren't set by this, and you can create several handles from the same reference.

The `GameObjectLoadingHandle` is a loading handle for game objects that adds the `GameObject` property. It returns the loaded game object when loading was successful, and `null` otherwise. Keep in mind that this is the loaded prefab asset, not an instance of it in the scene.

```cs
GameObjectLoadingHandle enemyHandle = new GameObjectLoadingHandle("Prefabs/Enemy");
enemyHandle.onCompleted += (handle) =>
{
	if (handle.IsSuccess)
	{
		Instantiate(enemyHandle.GameObject);
	}
};
```

The `ComponentLoadingHandle<T>` goes a step further and retrieves a component of type `T` from the loaded game object. It's available through its `Component` property once loading has succeeded, and is also returned by its `WaitForCompletion` method.

```cs
ComponentLoadingHandle<EnemyController> enemyHandle = new ComponentLoadingHandle<EnemyController>("Prefabs/Enemy");
EnemyController enemyPrefab = enemyHandle.WaitForCompletion();
```

### Multiple Assets

The multi-asset loading handles load all assets that match a set of keys, e.g. addresses or labels. First, the resource locations for the keys are loaded, filtered on the type of asset requested by the handle. Next, the assets at those locations are loaded. How the results of multiple keys are combined is decided by the `Addressables.MergeMode` value, which defaults to `Union`.

```cs
// Load all materials that have the "Environment" label.
MultiAssetLoadingHandle<Material> materialsHandle = new MultiAssetLoadingHandle<Material>("Environment");

// Load all enemy prefabs that are labeled as both "Enemy" and "Forest".
MultiComponentLoadingHandle<EnemyController> enemiesHandle = new MultiComponentLoadingHandle<EnemyController>(new List<string> { "Enemy", "Forest" }, Addressables.MergeMode.Intersection);
```

Similar to their single asset counterparts, the `MultiGameObjectLoadingHandle` provides the loaded game objects in its `GameObjects` property, and the `MultiComponentLoadingHandle<T>` provides the components found on those game objects in its `Components` property. Game objects without a component of type `T` are skipped, so the indices of `Components` don't necessarily match those of `GameObjects`. Both return `null` as long as loading hasn't succeeded.

When the resource locations fail to load, the handle is done without being successful, and its `onCompleted` event is invoked. Addressables itself reports the failure.

### Waiting for Completion

Loading handles can be waited on in several ways, depending on what suits your code best.

In a coroutine, the handle itself can be yielded, since every loading handle is also an `IEnumerator`:

```cs
private IEnumerator LoadLevel()
{
	AssetLoadingHandle<LevelData> handle = new AssetLoadingHandle<LevelData>("Levels/Level01");
	yield return handle;

	if (handle.IsSuccess)
	{
		Debug.Log($"Loaded level '{handle.Result.name}'.");
	}
}
```

In an asynchronous method, await its `Task` property. The task completes with the result, or `null` when loading failed. It is cancelled when the handle is disposed of before loading has finished:

```cs
private async Task LoadLevelAsync()
{
	AssetLoadingHandle<LevelData> handle = new AssetLoadingHandle<LevelData>("Levels/Level01");
	LevelData level = await handle.Task;
}
```

Subscribe to its `onCompleted` event to be notified when it's done. Each kind of handle passes itself on to its listeners as its own type, so its specific properties are available right away:

```cs
ComponentLoadingHandle<EnemyController> handle = new ComponentLoadingHandle<EnemyController>("Prefabs/Enemy");
handle.onCompleted += (h) =>
{
	if (h.IsSuccess)
	{
		Instantiate(h.Component);
	}
};
```

Or block until it's done by calling `WaitForCompletion`. This calls Addressables' `WaitForCompletion` on the underlying operations and returns the result immediately if loading was already done.

The underlying Addressables operations remain available through the `LoadingHandle` property of single asset handles, and through the `ResourceLocationLoadingHandle` and `AssetsLoadingHandle` properties of multi-asset handles.

### Releasing Assets

Loaded assets stay in memory until their loading handle is disposed of. Calling `Dispose` releases the underlying Addressables operations, after which the asset(s) and the results of the handle should no longer be used.

```cs
private GameObjectLoadingHandle enemyHandle;

private void Awake()
{
	enemyHandle = new GameObjectLoadingHandle("Prefabs/Enemy");
}

private void OnDestroy()
{
	enemyHandle.Dispose();
}
```

A handle can be disposed of while its asset is still loading. The handle is then done right away, so a coroutine yielding it continues, and it releases its operations as soon as they finish loading, without invoking its `onCompleted` event. A multi-asset handle disposed of before its resource locations are loaded doesn't start loading the assets at all. Disposing of a handle more than once has no further effect.

## Component References

Unity's `AssetReferenceGameObject` lets you assign any game object in the inspector. The `ComponentReference<T>` asset reference narrows this down to game objects that have a component of type `T` on them, so that no other prefabs can be assigned by mistake. In the editor, its `editorAsset` property returns that component instead of the game object.

Use it together with the `ComponentLoadingHandle<T>` to load the component at runtime:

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

## Editor Utilities

The `AddressableAssetSettingsExtensions` class provides a few extension methods on Unity's `AddressableAssetSettings` to check how an asset is registered with Addressables:

* `IsAssetAddressable`: checks whether the asset is registered as an addressable asset.
* `FindAssetEntry`: finds the `AddressableAssetEntry` of the asset, or `null` if it isn't addressable.
* `FindAssetGroup`: finds the `AddressableAssetGroup` the asset is placed in, or `null` if it isn't addressable.

```cs
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using ImpossibleOdds.Editor.Addressables;

AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
if (settings.IsAssetAddressable(myPrefab))
{
	Debug.Log($"{myPrefab.name} is placed in group '{settings.FindAssetGroup(myPrefab).Name}'.");
}
```

These are editor-only and are not available in builds.

[Logo]: ./Images/ImpossibleOddsLogo.png
[AddressablesPackage]: https://docs.unity3d.com/Packages/com.unity.addressables@latest
