using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace ImpossibleOdds.Addressables
{
	using Addressables = UnityEngine.AddressableAssets.Addressables;

	/// <summary>
	/// A loading handle to load all assets of a certain type that match a set of keys.
	/// First, the resource locations matching the keys are loaded, after which the assets at those locations are loaded.
	/// </summary>
	/// <typeparam name="TObject">The type of the assets to load.</typeparam>
	public class MultiAssetLoadingHandle<TObject> : IMultiAddressablesLoadingHandle<TObject>
	where TObject : UnityEngine.Object
	{
		protected AsyncOperationHandle<IList<IResourceLocation>> locationLoadingHandle;
		protected AsyncOperationHandle<IList<TObject>> assetsLoadingHandle;

		private readonly TaskCompletionSource<IList<TObject>> taskCompletionSource = new TaskCompletionSource<IList<TObject>>(TaskCreationOptions.RunContinuationsAsynchronously);
		private Action<IAddressablesLoadingHandle> onCompletedUntyped = null;
		private bool isLocationLoadingProcessed = false;
		private bool isAssetsLoadingProcessed = false;
		private bool isLocationLoadingReleased = false;
		private bool isAssetsLoadingReleased = false;
		private bool isCompleted = false;
		private bool isSucceeded = false;

		/// <inheritdoc />
		public event Action<IMultiAddressablesLoadingHandle<TObject>> onCompleted;

		/// <inheritdoc />
		event Action<IAddressablesLoadingHandle> IAddressablesLoadingHandle.onCompleted
		{
			add => onCompletedUntyped += value;
			remove => onCompletedUntyped -= value;
		}

		/// <summary>
		/// The underlying Addressables operation that loads the resource locations.
		/// </summary>
		public AsyncOperationHandle<IList<IResourceLocation>> ResourceLocationLoadingHandle => locationLoadingHandle;

		/// <summary>
		/// The underlying Addressables operation that loads the assets.
		/// Only valid once the resource locations have been loaded successfully.
		/// </summary>
		public AsyncOperationHandle<IList<TObject>> AssetsLoadingHandle => assetsLoadingHandle;

		/// <inheritdoc />
		public bool IsDone => isCompleted || IsDisposed;

		/// <inheritdoc />
		public float Progress
		{
			get
			{
				if (isCompleted)
				{
					return 1f;
				}

				return (!IsDisposed && assetsLoadingHandle.IsValid()) ? assetsLoadingHandle.PercentComplete : 0f;
			}
		}

		/// <inheritdoc />
		public bool IsSuccess => isCompleted && isSucceeded && !IsDisposed;

		/// <inheritdoc />
		public bool IsDisposed
		{
			get;
			private set;
		}

		/// <inheritdoc />
		public IList<TObject> Result => IsSuccess ? assetsLoadingHandle.Result : null;

		/// <inheritdoc />
		public Task<IList<TObject>> Task => taskCompletionSource.Task;

		/// <inheritdoc />
		object IAddressablesLoadingHandle.Result => Result;

		/// <inheritdoc />
		object IEnumerator.Current => null;

		/// <inheritdoc />
		Task IAddressablesLoadingHandle.Task => Task;

		/// <summary>
		/// Load all assets matching a single key, e.g. an address or label.
		/// </summary>
		/// <param name="key">The key of the assets to load.</param>
		public MultiAssetLoadingHandle(string key)
		: this(new string[] { key })
		{ }

		/// <summary>
		/// Load all assets matching a set of keys, e.g. addresses or labels.
		/// </summary>
		/// <param name="keys">The keys of the assets to load.</param>
		/// <param name="mergeMode">How the results of multiple keys are combined.</param>
		public MultiAssetLoadingHandle(IEnumerable keys, Addressables.MergeMode mergeMode = Addressables.MergeMode.Union)
		: this(Addressables.LoadResourceLocationsAsync(keys, mergeMode, typeof(TObject)))
		{ }

		/// <summary>
		/// Hook this loading handle into an existing/ongoing resource location loading operation.
		/// The loading handle takes over ownership of the operation, and releases it when it's disposed of.
		/// </summary>
		/// <param name="locationLoadingHandle">The resource location loading operation to hook into.</param>
		public MultiAssetLoadingHandle(AsyncOperationHandle<IList<IResourceLocation>> locationLoadingHandle)
		{
			if (!locationLoadingHandle.IsValid())
			{
				throw new ArgumentException("The handle is not valid.", nameof(locationLoadingHandle));
			}

			this.locationLoadingHandle = locationLoadingHandle;
			this.locationLoadingHandle.Completed += OnLocationLoadingCompleted;
		}

		/// <summary>
		/// Releases the underlying loading operations. Operations that are still in progress
		/// are released as soon as they complete, and no completion events are invoked anymore.
		/// </summary>
		public virtual void Dispose()
		{
			if (IsDisposed)
			{
				return;
			}

			IsDisposed = true;

			if (!isCompleted)
			{
				taskCompletionSource.TrySetCanceled();
			}

			if (isAssetsLoadingProcessed)
			{
				ReleaseAssetsLoading();
			}

			if (isLocationLoadingProcessed)
			{
				ReleaseLocationLoading();
			}
		}

		/// <inheritdoc />
		public IList<TObject> WaitForCompletion()
		{
			if (IsDisposed)
			{
				return null;
			}

			if (!isLocationLoadingProcessed)
			{
				locationLoadingHandle.WaitForCompletion();
				if (locationLoadingHandle.IsValid() && locationLoadingHandle.IsDone)
				{
					OnLocationLoadingCompleted(locationLoadingHandle);
				}
			}

			if (!isAssetsLoadingProcessed && assetsLoadingHandle.IsValid())
			{
				assetsLoadingHandle.WaitForCompletion();
				if (assetsLoadingHandle.IsValid() && assetsLoadingHandle.IsDone)
				{
					OnAssetsLoadingCompleted(assetsLoadingHandle);
				}
			}

			return Result;
		}

		/// <summary>
		/// Starts loading the assets at the given resource locations.
		/// </summary>
		/// <param name="locations">The resource locations of the assets to load.</param>
		/// <returns>The loading operation of the assets.</returns>
		protected virtual AsyncOperationHandle<IList<TObject>> LoadAssets(IList<IResourceLocation> locations)
		{
			return Addressables.LoadAssetsAsync<TObject>(locations, null);
		}

		/// <summary>
		/// Invokes the completion events of this loading handle. Override this to invoke additional events,
		/// but make sure to call the base implementation as well.
		/// </summary>
		protected virtual void InvokeCompletedEvents()
		{
			onCompleted.InvokeIfNotNull(this);
			onCompletedUntyped.InvokeIfNotNull(this);
		}

		/// <inheritdoc />
		bool IEnumerator.MoveNext()
		{
			return !IsDone;
		}

		/// <inheritdoc />
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		/// <inheritdoc />
		object IAddressablesLoadingHandle.WaitForCompletion()
		{
			return WaitForCompletion();
		}

		private void OnLocationLoadingCompleted(AsyncOperationHandle<IList<IResourceLocation>> handle)
		{
			// The completion can be processed both by the operation's callback and by waiting for completion.
			if (isLocationLoadingProcessed)
			{
				return;
			}

			isLocationLoadingProcessed = true;

			if (IsDisposed)
			{
				ReleaseLocationLoading();
				return;
			}

			if (locationLoadingHandle.Status != AsyncOperationStatus.Succeeded)
			{
				Complete(false);
				return;
			}

			assetsLoadingHandle = LoadAssets(locationLoadingHandle.Result);
			assetsLoadingHandle.Completed += OnAssetsLoadingCompleted;
		}

		private void OnAssetsLoadingCompleted(AsyncOperationHandle<IList<TObject>> handle)
		{
			// The completion can be processed both by the operation's callback and by waiting for completion.
			if (isAssetsLoadingProcessed)
			{
				return;
			}

			isAssetsLoadingProcessed = true;

			if (IsDisposed)
			{
				ReleaseAssetsLoading();
				return;
			}

			Complete(assetsLoadingHandle.Status == AsyncOperationStatus.Succeeded);
		}

		private void Complete(bool succeeded)
		{
			isCompleted = true;
			isSucceeded = succeeded;
			taskCompletionSource.TrySetResult(Result);
			InvokeCompletedEvents();
		}

		private void ReleaseLocationLoading()
		{
			if (isLocationLoadingReleased)
			{
				return;
			}

			isLocationLoadingReleased = true;
			if (locationLoadingHandle.IsValid())
			{
				Addressables.Release(locationLoadingHandle);
			}
		}

		private void ReleaseAssetsLoading()
		{
			if (isAssetsLoadingReleased)
			{
				return;
			}

			isAssetsLoadingReleased = true;
			if (assetsLoadingHandle.IsValid())
			{
				Addressables.Release(assetsLoadingHandle);
			}
		}
	}
}
