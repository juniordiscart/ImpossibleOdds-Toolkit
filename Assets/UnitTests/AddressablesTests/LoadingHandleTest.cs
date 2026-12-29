namespace ImpossibleOdds.Addressables.Tests
{
	using System;
	using System.Collections;
	using System.Collections.Generic;
	using System.Threading.Tasks;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.AddressableAssets;
	using UnityEngine.ResourceManagement;
	using UnityEngine.ResourceManagement.AsyncOperations;
	using UnityEngine.TestTools;
	using Object = UnityEngine.Object;

	/// <summary>
	/// Tests the single asset loading handles. Runs in Play Mode, since Addressables only
	/// invokes deferred completion callbacks during the player loop.
	/// </summary>
	public class LoadingHandleTest
	{
		private Action<AsyncOperationHandle, Exception> exceptionHandler = null;
		private List<Object> createdObjects = null;

		[SetUp]
		public void SetUp()
		{
			// Failed test operations are expected, and shouldn't be logged as errors.
			exceptionHandler = ResourceManager.ExceptionHandler;
			ResourceManager.ExceptionHandler = null;
			createdObjects = new List<Object>();
		}

		[TearDown]
		public void TearDown()
		{
			ResourceManager.ExceptionHandler = exceptionHandler;
			foreach (Object obj in createdObjects)
			{
				Object.Destroy(obj);
			}
		}

		[Test]
		public void Constructor_InvalidHandle_Throws()
		{
			Assert.Throws<ArgumentException>(() => new GameObjectLoadingHandle(default(AsyncOperationHandle<GameObject>)));
		}

		[Test]
		public void Constructor_NullReference_Throws()
		{
			Assert.Throws<ArgumentNullException>(() => new AssetLoadingHandle<GameObject>((AssetReferenceT<GameObject>)null));
		}

		[Test]
		public void OnCompleted_AllEventLevels_EachInvokedOnce()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			ComponentLoadingHandle<BoxCollider> handle = new ComponentLoadingHandle<BoxCollider>(operation.Start());
			int untypedCount = 0, typedCount = 0, assetCount = 0, componentCount = 0;
			object untypedSender = null, typedSender = null, assetSender = null, componentSender = null;

			((IAddressablesLoadingHandle)handle).onCompleted += (h) => { untypedCount++; untypedSender = h; };
			((IAddressablesLoadingHandle<GameObject>)handle).onCompleted += (h) => { typedCount++; typedSender = h; };
			((AssetLoadingHandle<GameObject>)handle).onCompleted += (h) => { assetCount++; assetSender = h; };
			handle.onCompleted += (h) => { componentCount++; componentSender = h; };
			operation.Finish(CreateGameObject(), true);

			Assert.AreEqual(1, untypedCount);
			Assert.AreEqual(1, typedCount);
			Assert.AreEqual(1, assetCount);
			Assert.AreEqual(1, componentCount);
			Assert.AreSame(handle, untypedSender);
			Assert.AreSame(handle, typedSender);
			Assert.AreSame(handle, assetSender);
			Assert.AreSame(handle, componentSender);
			handle.Dispose();
		}

		[Test]
		public void OnCompleted_UnsubscribedUntypedSubscriber_NotInvoked()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			GameObjectLoadingHandle handle = new GameObjectLoadingHandle(operation.Start());
			IAddressablesLoadingHandle untyped = handle;
			int count = 0;
			Action<IAddressablesLoadingHandle> listener = (h) => count++;

			untyped.onCompleted += listener;
			untyped.onCompleted -= listener;
			operation.Finish(CreateGameObject(), true);

			Assert.AreEqual(0, count);
			handle.Dispose();
		}

		[Test]
		public void Succeeded_Properties_ReflectResult()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			ComponentLoadingHandle<BoxCollider> handle = new ComponentLoadingHandle<BoxCollider>(operation.Start());
			GameObject result = CreateGameObject();
			operation.Finish(result, true);

			Assert.IsTrue(handle.IsDone);
			Assert.IsTrue(handle.IsSuccess);
			Assert.IsFalse(((IEnumerator)handle).MoveNext());
			Assert.AreEqual(1f, handle.Progress);
			Assert.AreSame(result, handle.Result);
			Assert.AreSame(result, handle.GameObject);
			Assert.AreSame(result.GetComponent<BoxCollider>(), handle.Component);
			Assert.IsTrue(handle.Task.IsCompleted);
			Assert.AreSame(result, handle.Task.Result);
			handle.Dispose();
		}

		[Test]
		public void Progress_Pending_ReportsOperationProgress()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			operation.TestProgress = 0.5f;
			GameObjectLoadingHandle handle = new GameObjectLoadingHandle(operation.Start());

			Assert.AreEqual(0.5f, handle.Progress);
			Assert.IsFalse(handle.IsDone);
			Assert.IsTrue(((IEnumerator)handle).MoveNext());
			Assert.IsFalse(handle.Task.IsCompleted);
			handle.Dispose();
		}

		[UnityTest]
		public IEnumerator WaitForCompletion_OperationAlreadyFinished_EventsInvokedOnce()
		{
			// The operation is done before the handle subscribes, so Addressables defers its callback to the next update.
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			AsyncOperationHandle<GameObject> operationHandle = operation.Start();
			GameObject result = CreateGameObject();
			operation.Finish(result, true);

			ComponentLoadingHandle<BoxCollider> handle = new ComponentLoadingHandle<BoxCollider>(operationHandle);
			int typedCount = 0, componentCount = 0;
			((IAddressablesLoadingHandle<GameObject>)handle).onCompleted += (h) => typedCount++;
			handle.onCompleted += (h) => componentCount++;

			Assert.AreSame(result.GetComponent<BoxCollider>(), handle.WaitForCompletion());
			yield return WaitFrames();

			Assert.AreEqual(1, typedCount);
			Assert.AreEqual(1, componentCount);
			handle.Dispose();
			Assert.AreEqual(1, operation.DestroyCount);
		}

		[Test]
		public void WaitForCompletion_Pending_CompletesOnceAndReturnsResult()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			GameObject result = CreateGameObject();
			operation.WaitResult = result;
			GameObjectLoadingHandle handle = new GameObjectLoadingHandle(operation.Start());
			int count = 0;
			handle.onCompleted += (h) => count++;

			Assert.AreSame(result, handle.WaitForCompletion());
			Assert.AreSame(result, handle.WaitForCompletion());
			Assert.AreEqual(1, count);
			Assert.IsTrue(handle.IsSuccess);
			handle.Dispose();
		}

		[UnityTest]
		public IEnumerator Failed_EventInvokedOnceAndNotSuccessful()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			ComponentLoadingHandle<BoxCollider> handle = new ComponentLoadingHandle<BoxCollider>(operation.Start());
			int count = 0;
			handle.onCompleted += (h) => count++;

			operation.Finish(null, false);
			yield return handle;
			yield return WaitFrames();

			Assert.AreEqual(1, count);
			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.Component);
			Assert.IsTrue(handle.Task.IsCompleted);
			Assert.IsNull(handle.Task.Result);
			handle.Dispose();
			yield return WaitFrames();
			Assert.AreEqual(1, operation.DestroyCount);
		}

		[Test]
		public void Dispose_Pending_StopsWaitingAndReleasesOnCompletion()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			ComponentLoadingHandle<BoxCollider> handle = new ComponentLoadingHandle<BoxCollider>(operation.Start());
			int count = 0;
			handle.onCompleted += (h) => count++;

			handle.Dispose();

			Assert.IsTrue(handle.IsDisposed);
			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(((IEnumerator)handle).MoveNext());
			Assert.IsTrue(handle.Task.IsCanceled);
			Assert.AreEqual(0, operation.DestroyCount);

			operation.Finish(CreateGameObject(), true);

			Assert.AreEqual(0, count);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.Component);
			Assert.IsNull(handle.WaitForCompletion());
			Assert.AreEqual(1, operation.DestroyCount);
		}

		[Test]
		public void Dispose_Completed_ReleasesOnceAndClearsResults()
		{
			TestOperation<GameObject> operation = new TestOperation<GameObject>();
			ComponentLoadingHandle<BoxCollider> handle = new ComponentLoadingHandle<BoxCollider>(operation.Start());
			GameObject result = CreateGameObject();
			operation.Finish(result, true);
			Assert.AreSame(result.GetComponent<BoxCollider>(), handle.Component);

			handle.Dispose();
			handle.Dispose();

			Assert.AreEqual(1, operation.DestroyCount);
			Assert.AreEqual(TaskStatus.RanToCompletion, handle.Task.Status, "Disposing after completion shouldn't cancel the task.");
			Assert.AreSame(result, handle.Task.Result);
			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.GameObject);
			Assert.IsNull(handle.Component);
			Assert.IsNull(handle.WaitForCompletion());
			Assert.AreEqual(1f, handle.Progress);
		}

		private GameObject CreateGameObject()
		{
			GameObject obj = new GameObject("Addressables Test Object", typeof(BoxCollider));
			createdObjects.Add(obj);
			return obj;
		}

		private static IEnumerator WaitFrames()
		{
			yield return null;
			yield return null;
		}
	}
}
