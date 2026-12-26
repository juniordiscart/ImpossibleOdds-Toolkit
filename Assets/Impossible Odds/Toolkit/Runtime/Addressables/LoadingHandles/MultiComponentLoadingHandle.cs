using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace ImpossibleOdds.Addressables
{
	using Addressables = UnityEngine.AddressableAssets.Addressables;

	/// <summary>
	/// A loading handle for loading in multiple GameObjects with a specific type of component on it.
	/// </summary>
	/// <typeparam name="T">The type of the component to load.</typeparam>
	public class MultiComponentLoadingHandle<T> : MultiGameObjectLoadingHandle
	where T : Component
	{
		/// <summary>
		/// Invoked when the handle has finished loading.
		/// </summary>
		public new event Action<MultiComponentLoadingHandle<T>> onCompleted;

		private IList<T> components = null;

		/// <summary>
		/// The components of type T found on the loaded game objects, or null as long as loading hasn't succeeded.
		/// Game objects without a component of type T are skipped, so the indices of this list
		/// don't necessarily match those of the loaded game objects.
		/// </summary>
		public virtual IList<T> Components
		{
			get
			{
				if (components != null)
				{
					return components;
				}

				if (IsSuccess)
				{
					components = new List<T>(GameObjects.Count);
					foreach (GameObject obj in GameObjects)
					{
						if (obj == null)
						{
							continue;
						}

						T component = obj.GetComponent<T>();
						if (component != null)
						{
							components.Add(component);
						}
					}
				}

				return components;
			}
		}

		/// <summary>
		/// Hook this loading handle into an existing/ongoing resource location loading operation.
		/// The loading handle takes over ownership of the operation, and releases it when it's disposed of.
		/// </summary>
		/// <param name="locationLoadingHandle">The resource location loading operation to hook into.</param>
		public MultiComponentLoadingHandle(AsyncOperationHandle<IList<IResourceLocation>> locationLoadingHandle)
		: base(locationLoadingHandle)
		{ }

		/// <summary>
		/// Load all game objects matching a single key, e.g. an address or label.
		/// </summary>
		/// <param name="key">The key of the game objects to load.</param>
		public MultiComponentLoadingHandle(string key)
		: base(key)
		{ }

		/// <summary>
		/// Load all game objects matching a set of keys, e.g. addresses or labels.
		/// </summary>
		/// <param name="keys">The keys of the game objects to load.</param>
		public MultiComponentLoadingHandle(IEnumerable<string> keys)
		: base(keys)
		{ }

		/// <summary>
		/// Load all game objects matching a set of keys, e.g. addresses or labels.
		/// </summary>
		/// <param name="keys">The keys of the game objects to load.</param>
		/// <param name="mergeMode">How the results of multiple keys are combined.</param>
		public MultiComponentLoadingHandle(IEnumerable<string> keys, Addressables.MergeMode mergeMode)
		: base(keys, mergeMode)
		{ }

		/// <inheritdoc />
		public override void Dispose()
		{
			components = null;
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
