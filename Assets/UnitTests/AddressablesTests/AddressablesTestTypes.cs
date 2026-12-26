namespace ImpossibleOdds.Addressables.Tests
{
	using System;
	using System.Collections.Generic;
	using UnityEngine;
	using UnityEngine.ResourceManagement.AsyncOperations;
	using UnityEngine.ResourceManagement.ResourceLocations;
	using Addressables = UnityEngine.AddressableAssets.Addressables;

	/// <summary>
	/// An Addressables operation that's completed manually by the test, so that tests run without built content.
	/// </summary>
	public class TestOperation<T> : AsyncOperationBase<T>
	{
		/// <summary>
		/// How many times the operation was destroyed, i.e. its reference count dropped to 0.
		/// </summary>
		public int DestroyCount
		{
			get;
			private set;
		}

		/// <summary>
		/// Has the operation been finished by the test?
		/// </summary>
		public bool IsFinished
		{
			get;
			private set;
		}

		/// <summary>
		/// The progress reported by the operation.
		/// </summary>
		public float TestProgress
		{
			get;
			set;
		}

		/// <summary>
		/// Can waiting for completion finish the operation?
		/// </summary>
		public bool CompleteOnWait
		{
			get;
			set;
		} = true;

		/// <summary>
		/// The result the operation finishes with when it's waited on.
		/// </summary>
		public T WaitResult
		{
			get;
			set;
		}

		/// <summary>
		/// Whether the operation succeeds when it's waited on.
		/// </summary>
		public bool WaitSuccess
		{
			get;
			set;
		} = true;

		/// <inheritdoc />
		protected override float Progress => TestProgress;

		/// <summary>
		/// Start the operation in the Addressables resource manager.
		/// </summary>
		public AsyncOperationHandle<T> Start()
		{
			return Addressables.ResourceManager.StartOperation(this, default);
		}

		/// <summary>
		/// Complete the operation. Successful operations invoke their completion callbacks immediately,
		/// failed ones on the next resource manager update.
		/// </summary>
		public void Finish(T result, bool success)
		{
			IsFinished = true;
			Complete(result, success, success ? null : new Exception("Test operation failed."));
		}

		/// <inheritdoc />
		protected override void Execute()
		{ }

		/// <inheritdoc />
		protected override void Destroy()
		{
			DestroyCount++;
		}

		/// <inheritdoc />
		protected override bool InvokeWaitForCompletion()
		{
			if (!IsFinished && CompleteOnWait)
			{
				Finish(WaitResult, WaitSuccess);
			}

			return true;
		}
	}

	/// <summary>
	/// A multi-component loading handle that loads its assets through test operations instead of Addressables.
	/// </summary>
	public class TestMultiComponentLoadingHandle : MultiComponentLoadingHandle<BoxCollider>
	{
		private readonly Func<TestOperation<IList<GameObject>>> assetsOperationFactory;

		/// <summary>
		/// The assets operations started by this handle.
		/// </summary>
		public List<TestOperation<IList<GameObject>>> AssetsOperations
		{
			get;
		} = new List<TestOperation<IList<GameObject>>>();

		public TestOperation<IList<GameObject>> AssetsOperation => (AssetsOperations.Count > 0) ? AssetsOperations[0] : null;

		public TestMultiComponentLoadingHandle(AsyncOperationHandle<IList<IResourceLocation>> locationLoadingHandle, Func<TestOperation<IList<GameObject>>> assetsOperationFactory)
		: base(locationLoadingHandle)
		{
			this.assetsOperationFactory = assetsOperationFactory;
		}

		/// <inheritdoc />
		protected override AsyncOperationHandle<IList<GameObject>> LoadAssets(IList<IResourceLocation> locations)
		{
			TestOperation<IList<GameObject>> operation = assetsOperationFactory();
			AssetsOperations.Add(operation);
			return operation.Start();
		}
	}
}
