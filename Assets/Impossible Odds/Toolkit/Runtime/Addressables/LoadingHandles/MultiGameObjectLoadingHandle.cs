using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace ImpossibleOdds.Addressables
{
	using Addressables = UnityEngine.AddressableAssets.Addressables;

	/// <summary>
	/// A loading handle to load in multiple game objects.
	/// </summary>
	public class MultiGameObjectLoadingHandle : MultiAssetLoadingHandle<GameObject>
	{
		/// <summary>
		/// The result of the loading operation, or null as long as loading hasn't succeeded.
		/// </summary>
		public IList<GameObject> GameObjects => Result;

		/// <summary>
		/// Hook this loading handle into an existing/ongoing resource location loading operation.
		/// The loading handle takes over ownership of the operation, and releases it when it's disposed of.
		/// </summary>
		/// <param name="locationLoadingHandle">The resource location loading operation to hook into.</param>
		public MultiGameObjectLoadingHandle(AsyncOperationHandle<IList<IResourceLocation>> locationLoadingHandle)
		: base(locationLoadingHandle)
		{ }

		/// <summary>
		/// Load all game objects matching a single key, e.g. an address or label.
		/// </summary>
		/// <param name="key">The key of the game objects to load.</param>
		public MultiGameObjectLoadingHandle(string key)
		: base(key)
		{ }

		/// <summary>
		/// Load all game objects matching a set of keys, e.g. addresses or labels.
		/// </summary>
		/// <param name="keys">The keys of the game objects to load.</param>
		public MultiGameObjectLoadingHandle(IEnumerable<string> keys)
		: base(keys)
		{ }

		/// <summary>
		/// Load all game objects matching a set of keys, e.g. addresses or labels.
		/// </summary>
		/// <param name="keys">The keys of the game objects to load.</param>
		/// <param name="mergeMode">How the results of multiple keys are combined.</param>
		public MultiGameObjectLoadingHandle(IEnumerable<string> keys, Addressables.MergeMode mergeMode)
		: base(keys, mergeMode)
		{ }
	}
}
