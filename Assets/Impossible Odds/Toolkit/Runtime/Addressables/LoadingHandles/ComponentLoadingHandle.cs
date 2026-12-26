using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace ImpossibleOdds.Addressables
{
	/// <summary>
	/// A loading handle to retrieve a GameObject with a component of a specific type on it.
	/// </summary>
	/// <typeparam name="T">The type of component to retrieve from the loaded game object.</typeparam>
	public class ComponentLoadingHandle<T> : GameObjectLoadingHandle, IComponentLoadingHandle<T>
	where T : Component
	{
		/// <inheritdoc />
		public new event Action<IComponentLoadingHandle<T>> onCompleted;

		private T componentCache = null;

		/// <inheritdoc />
		public virtual T Component
		{
			get
			{
				if (componentCache != null)
				{
					return componentCache;
				}

				if (IsSuccess && (GameObject != null))
				{
					componentCache = GameObject.GetComponent<T>();
				}

				return componentCache;
			}
		}

		/// <summary>
		/// Load the game object using its asset address.
		/// </summary>
		/// <param name="assetAddress">The address of the game object.</param>
		public ComponentLoadingHandle(string assetAddress)
		: base(assetAddress)
		{ }

		/// <summary>
		/// Hook this loading handle into an existing/ongoing loading operation.
		/// The loading handle takes over ownership of the operation, and releases it when it's disposed of.
		/// </summary>
		/// <param name="loadingHandle">The loading handle to hook into.</param>
		public ComponentLoadingHandle(AsyncOperationHandle<GameObject> loadingHandle)
		: base(loadingHandle)
		{ }

		/// <summary>
		/// Load the game object using an asset reference.
		/// </summary>
		/// <param name="gameObjectReference">The asset reference.</param>
		public ComponentLoadingHandle(AssetReferenceGameObject gameObjectReference)
		: base(gameObjectReference)
		{ }

		/// <summary>
		/// Load the game object using its resource location.
		/// </summary>
		/// <param name="location">The resource location of the game object.</param>
		public ComponentLoadingHandle(IResourceLocation location)
		: base(location)
		{ }

		/// <inheritdoc />
		public new T WaitForCompletion()
		{
			base.WaitForCompletion();
			return Component;
		}

		/// <inheritdoc />
		public override void Dispose()
		{
			componentCache = null;
			base.Dispose();
		}

		/// <inheritdoc />
		protected override void InvokeCompletedEvents()
		{
			base.InvokeCompletedEvents();
			onCompleted.InvokeIfNotNull(this);
		}
	}
}
