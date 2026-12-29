namespace ImpossibleOdds.Addressables.Tests
{
	using System;
	using System.Collections;
	using System.Collections.Generic;
	using System.Threading.Tasks;
	using NUnit.Framework;
	using UnityEngine;
	using UnityEngine.ResourceManagement;
	using UnityEngine.ResourceManagement.AsyncOperations;
	using UnityEngine.ResourceManagement.ResourceLocations;
	using UnityEngine.TestTools;
	using Object = UnityEngine.Object;

	/// <summary>
	/// Tests the multi-asset loading handles. Runs in Play Mode, since Addressables only
	/// invokes deferred completion callbacks during the player loop.
	/// </summary>
	public class MultiAssetLoadingHandleTest
	{
		private Action<AsyncOperationHandle, Exception> exceptionHandler = null;
		private List<Object> createdObjects = null;
		private TestOperation<IList<IResourceLocation>> locationOperation = null;

		[SetUp]
		public void SetUp()
		{
			// Failed test operations are expected, and shouldn't be logged as errors.
			exceptionHandler = ResourceManager.ExceptionHandler;
			ResourceManager.ExceptionHandler = null;
			createdObjects = new List<Object>();
			locationOperation = new TestOperation<IList<IResourceLocation>>();
			locationOperation.WaitResult = new List<IResourceLocation>();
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
			Assert.Throws<ArgumentException>(() => new MultiGameObjectLoadingHandle(default(AsyncOperationHandle<IList<IResourceLocation>>)));
		}

		[Test]
		public void OnCompleted_UnsubscribedUntypedSubscriber_NotInvoked()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			IAddressablesLoadingHandle untyped = handle;
			int count = 0;
			Action<IAddressablesLoadingHandle> listener = (h) => count++;

			untyped.onCompleted += listener;
			untyped.onCompleted -= listener;
			locationOperation.Finish(new List<IResourceLocation>(), true);
			handle.AssetsOperation.Finish(CreateResult(), true);

			Assert.AreEqual(0, count);
			handle.Dispose();
		}

		[Test]
		public void OnCompleted_AllEventLevels_EachInvokedOnce()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			int untypedCount = 0, typedCount = 0, componentCount = 0;
			object untypedSender = null, typedSender = null, componentSender = null;
			((IAddressablesLoadingHandle)handle).onCompleted += (h) => { untypedCount++; untypedSender = h; };
			((IMultiAddressablesLoadingHandle<GameObject>)handle).onCompleted += (h) => { typedCount++; typedSender = h; };
			handle.onCompleted += (h) => { componentCount++; componentSender = h; };

			locationOperation.Finish(new List<IResourceLocation>(), true);
			handle.AssetsOperation.Finish(CreateResult(), true);

			Assert.AreEqual(1, untypedCount);
			Assert.AreEqual(1, typedCount);
			Assert.AreEqual(1, componentCount);
			Assert.AreSame(handle, untypedSender);
			Assert.AreSame(handle, typedSender);
			Assert.AreSame(handle, componentSender);
			handle.Dispose();
		}

		[Test]
		public void Succeeded_Properties_ReflectResult()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			IList<GameObject> result = CreateResult();
			locationOperation.Finish(new List<IResourceLocation>(), true);
			handle.AssetsOperation.Finish(result, true);

			Assert.IsTrue(handle.IsDone);
			Assert.IsTrue(handle.IsSuccess);
			Assert.IsFalse(((IEnumerator)handle).MoveNext());
			Assert.AreEqual(1f, handle.Progress);
			Assert.AreSame(result, handle.Result);
			Assert.AreSame(result, handle.GameObjects);
			CollectionAssert.AreEqual(new[] { result[0].GetComponent<BoxCollider>() }, handle.Components, "Only the first game object has the component.");
			Assert.IsTrue(handle.Task.IsCompleted);
			Assert.AreSame(result, handle.Task.Result);
			handle.Dispose();
		}

		[Test]
		public void Pending_LocationsLoading_NotDoneAndTaskAvailable()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();

			Assert.IsFalse(handle.IsDone);
			Assert.IsTrue(((IEnumerator)handle).MoveNext());
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.Components);
			Assert.AreEqual(0f, handle.Progress);
			Assert.IsFalse(handle.Task.IsCompleted);
			handle.Dispose();
		}

		[Test]
		public void Progress_AssetsLoading_ReportsAssetsProgress()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle(() => new TestOperation<IList<GameObject>>() { TestProgress = 0.25f });
			locationOperation.Finish(new List<IResourceLocation>(), true);

			Assert.AreEqual(0.25f, handle.Progress);
			Assert.IsFalse(handle.IsDone);
			handle.Dispose();
		}

		[UnityTest]
		public IEnumerator WaitForCompletion_LocationsAlreadyLoaded_LoadsAssetsOnceAndCompletesOnce()
		{
			// The locations are loaded before the handle subscribes, so Addressables defers its callback to the next update.
			AsyncOperationHandle<IList<IResourceLocation>> locationHandle = locationOperation.Start();
			locationOperation.Finish(new List<IResourceLocation>(), true);
			IList<GameObject> result = CreateResult();
			TestMultiComponentLoadingHandle handle = new TestMultiComponentLoadingHandle(locationHandle, () => new TestOperation<IList<GameObject>>() { WaitResult = result });
			int count = 0;
			handle.onCompleted += (h) => count++;

			Assert.AreSame(result, handle.WaitForCompletion());
			yield return WaitFrames();

			Assert.AreEqual(1, handle.AssetsOperations.Count);
			Assert.AreEqual(1, count);
			Assert.IsTrue(handle.IsSuccess);
			handle.Dispose();
			Assert.AreEqual(1, locationOperation.DestroyCount);
			Assert.AreEqual(1, handle.AssetsOperation.DestroyCount);
		}

		[UnityTest]
		public IEnumerator WaitForCompletion_Pending_CompletesOnce()
		{
			IList<GameObject> result = CreateResult();
			TestMultiComponentLoadingHandle handle = CreateHandle(() => new TestOperation<IList<GameObject>>() { WaitResult = result });
			int count = 0;
			handle.onCompleted += (h) => count++;

			Assert.AreSame(result, handle.WaitForCompletion());
			Assert.AreSame(result, handle.WaitForCompletion());
			yield return WaitFrames();

			Assert.AreEqual(1, handle.AssetsOperations.Count);
			Assert.AreEqual(1, count);
			Assert.IsTrue(handle.IsSuccess);
			handle.Dispose();
		}

		[UnityTest]
		public IEnumerator LocationsFailed_CompletesWithoutSuccess()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			int count = 0;
			handle.onCompleted += (h) => count++;

			locationOperation.Finish(null, false);
			yield return handle;
			yield return WaitFrames();

			Assert.AreEqual(1, count);
			Assert.AreEqual(0, handle.AssetsOperations.Count);
			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.GameObjects);
			Assert.IsNull(handle.Components);
			Assert.IsTrue(handle.Task.IsCompleted);
			Assert.IsNull(handle.Task.Result);
			handle.Dispose();
			Assert.AreEqual(1, locationOperation.DestroyCount);
		}

		[UnityTest]
		public IEnumerator AssetsFailed_CompletesWithoutSuccess()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			int count = 0;
			handle.onCompleted += (h) => count++;

			locationOperation.Finish(new List<IResourceLocation>(), true);
			handle.AssetsOperation.Finish(null, false);
			yield return handle;
			yield return WaitFrames();

			Assert.AreEqual(1, count);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.Components);
			handle.Dispose();
			Assert.AreEqual(1, locationOperation.DestroyCount);
			Assert.AreEqual(1, handle.AssetsOperation.DestroyCount);
		}

		[Test]
		public void Dispose_LocationsPending_DoesNotLoadAssetsAndReleasesLocations()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			int count = 0;
			handle.onCompleted += (h) => count++;

			handle.Dispose();

			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(((IEnumerator)handle).MoveNext());
			Assert.IsTrue(handle.Task.IsCanceled);
			Assert.AreEqual(0, locationOperation.DestroyCount);

			locationOperation.Finish(new List<IResourceLocation>(), true);

			Assert.AreEqual(0, handle.AssetsOperations.Count);
			Assert.AreEqual(0, count);
			Assert.AreEqual(1, locationOperation.DestroyCount);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.WaitForCompletion());
		}

		[Test]
		public void Dispose_AssetsPending_ReleasesBothOperations()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			int count = 0;
			handle.onCompleted += (h) => count++;
			locationOperation.Finish(new List<IResourceLocation>(), true);

			handle.Dispose();

			Assert.AreEqual(1, locationOperation.DestroyCount);
			Assert.AreEqual(0, handle.AssetsOperation.DestroyCount);
			Assert.IsTrue(handle.Task.IsCanceled);

			handle.AssetsOperation.Finish(CreateResult(), true);

			Assert.AreEqual(1, handle.AssetsOperation.DestroyCount);
			Assert.AreEqual(0, count);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Components);
		}

		[Test]
		public void Dispose_Completed_ReleasesOnceAndClearsResults()
		{
			TestMultiComponentLoadingHandle handle = CreateHandle();
			locationOperation.Finish(new List<IResourceLocation>(), true);
			IList<GameObject> result = CreateResult();
			handle.AssetsOperation.Finish(result, true);
			Assert.IsNotNull(handle.Components);

			handle.Dispose();
			handle.Dispose();

			Assert.AreEqual(1, locationOperation.DestroyCount);
			Assert.AreEqual(1, handle.AssetsOperation.DestroyCount);
			Assert.AreEqual(TaskStatus.RanToCompletion, handle.Task.Status, "Disposing after completion shouldn't cancel the task.");
			Assert.AreSame(result, handle.Task.Result);
			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(handle.IsSuccess);
			Assert.IsNull(handle.Result);
			Assert.IsNull(handle.GameObjects);
			Assert.IsNull(handle.Components);
			Assert.IsNull(handle.WaitForCompletion());
		}

		private TestMultiComponentLoadingHandle CreateHandle(Func<TestOperation<IList<GameObject>>> assetsOperationFactory = null)
		{
			return new TestMultiComponentLoadingHandle(locationOperation.Start(), assetsOperationFactory ?? (() => new TestOperation<IList<GameObject>>()));
		}

		private IList<GameObject> CreateResult()
		{
			GameObject withComponent = new GameObject("Addressables Test Object", typeof(BoxCollider));
			GameObject withoutComponent = new GameObject("Addressables Test Object");
			createdObjects.Add(withComponent);
			createdObjects.Add(withoutComponent);
			return new List<GameObject>() { withComponent, withoutComponent };
		}

		private static IEnumerator WaitFrames()
		{
			yield return null;
			yield return null;
		}
	}
}
