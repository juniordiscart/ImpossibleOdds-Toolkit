using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace ImpossibleOdds.Addressables
{
	using Addressables = UnityEngine.AddressableAssets.Addressables;

	/// <summary>
	/// Generic loading handle that wraps a single Addressables loading operation.
	/// </summary>
	/// <typeparam name="TObject">Type of asset that should be expected to load by the loading handle.</typeparam>
	public class GenericLoadingHandle<TObject> : IAddressablesLoadingHandle<TObject>
	{
		protected readonly AsyncOperationHandle<TObject> loadingHandle;

		private readonly TaskCompletionSource<TObject> taskCompletionSource = new TaskCompletionSource<TObject>(TaskCreationOptions.RunContinuationsAsynchronously);
		private Action<IAddressablesLoadingHandle> onCompletedUntyped = null;
		private bool isCompleted = false;
		private bool isSucceeded = false;
		private bool isReleased = false;

		/// <inheritdoc />
		public event Action<IAddressablesLoadingHandle<TObject>> onCompleted;

		/// <inheritdoc />
		event Action<IAddressablesLoadingHandle> IAddressablesLoadingHandle.onCompleted
		{
			add => onCompletedUntyped += value;
			remove => onCompletedUntyped -= value;
		}

		/// <summary>
		/// The underlying Addressables loading operation.
		/// </summary>
		public AsyncOperationHandle<TObject> LoadingHandle => loadingHandle;

		/// <inheritdoc />
		public float Progress
		{
			get
			{
				if (isCompleted)
				{
					return 1f;
				}

				return (!IsDisposed && loadingHandle.IsValid()) ? loadingHandle.PercentComplete : 0f;
			}
		}

		/// <inheritdoc />
		public bool IsDone => isCompleted || IsDisposed;

		/// <inheritdoc />
		public bool IsSuccess => isCompleted && isSucceeded && !IsDisposed;

		/// <inheritdoc />
		public bool IsDisposed
		{
			get;
			private set;
		}

		/// <inheritdoc />
		public TObject Result => IsSuccess ? loadingHandle.Result : default;

		/// <inheritdoc />
		public Task<TObject> Task => taskCompletionSource.Task;

		/// <inheritdoc />
		object IAddressablesLoadingHandle.Result => Result;

		/// <inheritdoc />
		object IEnumerator.Current => null;

		/// <inheritdoc />
		Task IAddressablesLoadingHandle.Task => Task;

		/// <summary>
		/// Wrap an Addressables loading operation. The loading handle takes over ownership of the operation,
		/// and releases it when it's disposed of.
		/// </summary>
		/// <param name="loadingHandle">The loading operation to wrap.</param>
		public GenericLoadingHandle(AsyncOperationHandle<TObject> loadingHandle)
		{
			if (!loadingHandle.IsValid())
			{
				throw new ArgumentException("The handle is not valid.", nameof(loadingHandle));
			}

			this.loadingHandle = loadingHandle;
			this.loadingHandle.Completed += OnOperationCompleted;
		}

		/// <summary>
		/// Releases the underlying loading operation. When the operation is still in progress,
		/// it is released as soon as it completes, and no completion events are invoked anymore.
		/// </summary>
		public virtual void Dispose()
		{
			if (IsDisposed)
			{
				return;
			}

			IsDisposed = true;

			if (isCompleted)
			{
				Release();
			}
			else
			{
				taskCompletionSource.TrySetCanceled();
			}
		}

		/// <inheritdoc />
		public virtual TObject WaitForCompletion()
		{
			if (IsDisposed)
			{
				return default;
			}

			if (!isCompleted)
			{
				loadingHandle.WaitForCompletion();
				if (loadingHandle.IsValid() && loadingHandle.IsDone)
				{
					OnOperationCompleted(loadingHandle);
				}
			}

			return Result;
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

		private void Release()
		{
			if (isReleased)
			{
				return;
			}

			isReleased = true;
			if (loadingHandle.IsValid())
			{
				Addressables.Release(loadingHandle);
			}
		}

		private void OnOperationCompleted(AsyncOperationHandle<TObject> handle)
		{
			// The completion can be processed both by the operation's callback and by waiting for completion.
			if (isCompleted)
			{
				return;
			}

			isCompleted = true;

			// If the handle is already disposed of, then release the operation immediately.
			if (IsDisposed)
			{
				Release();
				return;
			}

			isSucceeded = loadingHandle.Status == AsyncOperationStatus.Succeeded;
			taskCompletionSource.TrySetResult(Result);
			InvokeCompletedEvents();
		}
	}
}
