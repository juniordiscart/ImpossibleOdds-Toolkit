using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ImpossibleOdds.Addressables
{
	/// <summary>
	/// A basic loading handle interface for fetching Addressable Assets.
	/// </summary>
	public interface IAddressablesLoadingHandle : IEnumerator, IDisposable
	{
		/// <summary>
		/// Invoked when the handle has finished loading, regardless of whether it succeeded.
		/// Not invoked when the handle is disposed of before loading has finished.
		/// </summary>
		event Action<IAddressablesLoadingHandle> onCompleted;

		/// <summary>
		/// Is the handle done loading the asset? Also true once the handle is disposed of.
		/// </summary>
		bool IsDone
		{
			get;
		}

		/// <summary>
		/// Did the handle succeed in loading the asset? Always false once the handle is disposed of.
		/// </summary>
		bool IsSuccess
		{
			get;
		}

		/// <summary>
		/// Is this loading handle disposed of?
		/// </summary>
		bool IsDisposed
		{
			get;
		}

		/// <summary>
		/// The normalized loading progress value.
		/// </summary>
		float Progress
		{
			get;
		}

		/// <summary>
		/// The loaded asset, if the operation succeeded. The default value otherwise.
		/// </summary>
		object Result
		{
			get;
		}

		/// <summary>
		/// The task for awaiting the loading asynchronously. It completes with the result when loading has finished,
		/// which is the default value when loading failed, and is cancelled when the handle is disposed of before loading has finished.
		/// </summary>
		Task Task
		{
			get;
		}

		/// <summary>
		/// Synchronously wait for the asset loading to complete.
		/// </summary>
		/// <returns>The result of the loading operation, or the default value when it failed or the handle was disposed of.</returns>
		object WaitForCompletion();
	}

	/// <summary>
	/// A generic loading handle interface to fetch an asset of a certain type.
	/// </summary>
	/// <typeparam name="TObject">The type of asset to fetch.</typeparam>
	public interface IAddressablesLoadingHandle<TObject> : IAddressablesLoadingHandle
	// where TObject : UnityEngine.Object
	{
		/// <summary>
		/// Invoked when the handle has finished loading.
		/// </summary>
		new event Action<IAddressablesLoadingHandle<TObject>> onCompleted;

		/// <summary>
		/// The loaded asset, if the operation succeeded.
		/// </summary>
		new TObject Result
		{
			get;
		}

		/// <summary>
		/// The task for awaiting the loading asynchronously.
		/// </summary>
		new Task<TObject> Task
		{
			get;
		}

		/// <summary>
		/// Synchronously wait for the asset loading to complete.
		/// </summary>
		new TObject WaitForCompletion();
	}

	/// <summary>
	/// A generic loading handle interface to fetch a collection of assets of the same type.
	/// </summary>
	/// <typeparam name="TObject">The type of the assets to fetch.</typeparam>
	public interface IMultiAddressablesLoadingHandle<TObject> : IAddressablesLoadingHandle
	where TObject : UnityEngine.Object
	{
		/// <summary>
		/// Invoked when the handle has finished loading.
		/// </summary>
		new event Action<IMultiAddressablesLoadingHandle<TObject>> onCompleted;

		/// <summary>
		/// The loaded assets, if the operation succeeded.
		/// </summary>
		new IList<TObject> Result
		{
			get;
		}

		/// <summary>
		/// The task for awaiting the loading asynchronously.
		/// </summary>
		new Task<IList<TObject>> Task
		{
			get;
		}

		/// <summary>
		/// Synchronously wait for the asset loading to complete.
		/// </summary>
		new IList<TObject> WaitForCompletion();
	}
}