using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace ImpossibleOdds.Addressables
{
	using Addressables = UnityEngine.AddressableAssets.Addressables;

	/// <summary>
	/// Generic loading handle to load in Unity-specific objects.
	/// </summary>
	/// <typeparam name="T">Unity-specific Object type.</typeparam>
	public class AssetLoadingHandle<T> : GenericLoadingHandle<T>
	where T : UnityEngine.Object
	{
		/// <summary>
		/// Invoked when the handle has finished loading.
		/// </summary>
		public new event Action<AssetLoadingHandle<T>> onCompleted;

		/// <summary>
		/// Load the object using its asset address.
		/// </summary>
		/// <param name="assetAddress">The address of the asset.</param>
		public AssetLoadingHandle(string assetAddress)
		: base(Addressables.LoadAssetAsync<T>(assetAddress))
		{ }

		/// <summary>
		/// Load the object using an asset reference. The asset is loaded using the reference's runtime key,
		/// which includes its sub-object, if any.
		/// </summary>
		/// <param name="reference">The asset reference.</param>
		public AssetLoadingHandle(AssetReferenceT<T> reference)
		: base(LoadFromReference(reference))
		{ }

		/// <summary>
		/// Load the object using its resource location.
		/// </summary>
		/// <param name="location">The resource location of the asset.</param>
		public AssetLoadingHandle(IResourceLocation location)
		: base(Addressables.LoadAssetAsync<T>(location))
		{ }

		/// <summary>
		/// Hook this loading handle into an existing/ongoing loading operation.
		/// The loading handle takes over ownership of the operation, and releases it when it's disposed of.
		/// </summary>
		/// <param name="loadingHandle">The loading handle to hook into.</param>
		public AssetLoadingHandle(AsyncOperationHandle<T> loadingHandle)
		: base(loadingHandle)
		{ }

		/// <inheritdoc />
		protected override void InvokeCompletedEvents()
		{
			base.InvokeCompletedEvents();
			onCompleted.InvokeIfNotNull(this);
		}

		private static AsyncOperationHandle<T> LoadFromReference(AssetReference reference)
		{
			if (reference == null)
			{
				throw new ArgumentNullException(nameof(reference));
			}

			return Addressables.LoadAssetAsync<T>(reference.RuntimeKey);
		}
	}
}
