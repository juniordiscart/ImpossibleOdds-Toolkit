using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace ImpossibleOdds.Addressables
{
	/// <summary>
	/// A loading handle specifically for loading GameObjects.
	/// </summary>
	public class GameObjectLoadingHandle : AssetLoadingHandle<GameObject>
	{
		/// <summary>
		/// The loaded GameObject when the loading operation succeeds.
		/// </summary>
		public GameObject GameObject => Result;

		/// <summary>
		/// Load the game object using its asset address.
		/// </summary>
		/// <param name="assetAddress">The address of the game object.</param>
		public GameObjectLoadingHandle(string assetAddress)
		: base(assetAddress)
		{ }

		/// <summary>
		/// Hook this loading handle into an existing/ongoing loading operation.
		/// The loading handle takes over ownership of the operation, and releases it when it's disposed of.
		/// </summary>
		/// <param name="loadingHandle">The loading handle to hook into.</param>
		public GameObjectLoadingHandle(AsyncOperationHandle<GameObject> loadingHandle)
		: base(loadingHandle)
		{ }

		/// <summary>
		/// Load the game object using an asset reference.
		/// </summary>
		/// <param name="gameObjectReference">The asset reference.</param>
		public GameObjectLoadingHandle(AssetReferenceGameObject gameObjectReference)
		: base(gameObjectReference)
		{ }

		/// <summary>
		/// Load the game object using its resource location.
		/// </summary>
		/// <param name="location">The resource location of the game object.</param>
		public GameObjectLoadingHandle(IResourceLocation location)
		: base(location)
		{ }
	}
}
