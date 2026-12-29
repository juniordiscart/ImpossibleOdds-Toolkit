using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ImpossibleOdds.Weblink;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.Weblink
{
	public class WeblinkMessengerTest
	{
		private class RecordingCallback
		{
			public int invokeCount;

			[TestResponseCallback(typeof(TestResponse))]
			private void OnResponse()
			{
				invokeCount++;
			}
		}

		private class SelfRemovingCallback
		{
			private readonly IWeblinkMessenger messenger;
			public int invokeCount;

			public SelfRemovingCallback(IWeblinkMessenger messenger)
			{
				this.messenger = messenger;
			}

			[TestResponseCallback(typeof(TestResponse))]
			private void OnResponse()
			{
				invokeCount++;
				messenger.RemoveCallback(this);
			}
		}

		private class RegisteringCallback
		{
			private readonly IWeblinkMessenger messenger;
			private readonly object toRegister;

			public RegisteringCallback(IWeblinkMessenger messenger, object toRegister)
			{
				this.messenger = messenger;
				this.toRegister = toRegister;
			}

			[TestResponseCallback(typeof(TestResponse))]
			private void OnResponse()
			{
				messenger.RegisterCallback(toRegister);
			}
		}

		private class RemovingCallback
		{
			private readonly IWeblinkMessenger messenger;
			public object toRemove;

			public RemovingCallback(IWeblinkMessenger messenger)
			{
				this.messenger = messenger;
			}

			[TestResponseCallback(typeof(TestResponse))]
			private void OnResponse()
			{
				messenger.RemoveCallback(toRemove);
			}
		}

		private class ParameterCallback
		{
			public TestResponse receivedResponse;
			public ITestRequest receivedRequest;
			public TestMessageHandle receivedHandle;

			[TestResponseCallback(typeof(TestResponse))]
			private void OnResponse(TestResponse response, TestMessageHandle handle, ITestRequest request)
			{
				receivedResponse = response;
				receivedHandle = handle;
				receivedRequest = request;
			}
		}

		private class ResponseTypeCallbacks
		{
			public readonly List<string> invoked = new List<string>();

			[TestResponseCallback(typeof(TestResponse))]
			private void OnTestResponse()
			{
				invoked.Add(nameof(TestResponse));
			}

			[TestResponseCallback(typeof(DerivedTestResponse))]
			private void OnDerivedTestResponse()
			{
				invoked.Add(nameof(DerivedTestResponse));
			}

			[TestResponseCallback(typeof(OtherResponse))]
			private void OnOtherResponse()
			{
				invoked.Add(nameof(OtherResponse));
			}
		}

		private class ThrowingCallback
		{
			public int laterMethodInvokeCount;

			// Whichever of the two methods runs first, the other one should still be invoked.
			[TestResponseCallback(typeof(TestResponse))]
			private void AThrowingResponse()
			{
				throw new InvalidOperationException("Callback failure");
			}

			[TestResponseCallback(typeof(TestResponse))]
			private void BLaterResponse()
			{
				laterMethodInvokeCount++;
			}
		}

		private TestMessenger messenger;

		[SetUp]
		public void SetUp()
		{
			messenger = new TestMessenger();
		}

		[Test]
		public void SendRequestRegistersPendingHandle()
		{
			TestRequest request = new TestRequest();
			TestMessageHandle handle = messenger.SendRequest(request);

			Assert.IsTrue(messenger.IsPending(request));
			Assert.AreSame(handle, messenger.GetMessageHandle(request));
			Assert.AreEqual(1, messenger.Count);
		}

		[Test]
		public void InstantiatedResponseHasTheTypeDeclaredByTheRequest()
		{
			OverridingTestRequest request = new OverridingTestRequest();
			TestMessageHandle handle = messenger.SendRequest(request);
			messenger.Complete(handle);

			Assert.IsFalse(messenger.IsPending(request));
			Assert.AreEqual(typeof(DerivedTestResponse), handle.Response.GetType());
		}

		[Test]
		public void StopThroughUntypedInterfaceStopsRequestWithoutThrowing()
		{
			TestRequest request = new TestRequest();
			messenger.SendRequest(request);

			Assert.DoesNotThrow(() => ((IWeblinkMessenger)messenger).Stop(request));
			Assert.IsFalse(messenger.IsPending(request));
		}

		[Test]
		public void StopReportsTheHandleAsStoppedWithoutNotifying()
		{
			RecordingCallback callback = new RecordingCallback();
			int eventCount = 0;
			messenger.RegisterCallback(callback);
			messenger.onMessageCompleted += h => eventCount++;
			messenger.onMessageFailed += h => eventCount++;

			TestRequest request = new TestRequest();
			TestMessageHandle handle = messenger.SendRequest(request);
			messenger.Stop(request);

			// TestMessenger.HandleStopped also asserts the request is no longer pending when it's called.
			CollectionAssert.AreEqual(new[] { handle }, messenger.stoppedHandles);
			Assert.IsFalse(messenger.IsPending(request));
			Assert.AreEqual(0, callback.invokeCount);
			Assert.AreEqual(0, eventCount);
		}

		[Test]
		public void StoppingRequestThatIsNotPendingDoesNothing()
		{
			messenger.Stop(new TestRequest());
			messenger.StopAll();

			Assert.IsEmpty(messenger.stoppedHandles);
			Assert.IsEmpty(messenger.removedRequests);
		}

		[Test]
		public void StopAllStopsEveryPendingHandleThroughRemovePendingRequest()
		{
			TestRequest requestA = new TestRequest();
			TestRequest requestB = new TestRequest();
			TestMessageHandle handleA = messenger.SendRequest(requestA);
			TestMessageHandle handleB = messenger.SendRequest(requestB);

			messenger.StopAll();

			Assert.AreEqual(0, messenger.Count);
			CollectionAssert.AreEquivalent(new[] { requestA, requestB }, messenger.removedRequests);
			CollectionAssert.AreEquivalent(new[] { handleA, handleB }, messenger.stoppedHandles);
		}

		[Test]
		public void StopThroughUntypedInterfaceRejectsForeignRequestType()
		{
			Assert.Throws<ArgumentException>(() => ((IWeblinkMessenger)messenger).Stop(new ForeignRequest()));
		}

		[Test]
		public void TypedAndUntypedCompletedListenersCanBeMixed()
		{
			List<string> calls = new List<string>();
			Action<TestMessageHandle> typedA = h => calls.Add("typedA");
			Action<IWeblinkMessageHandle> untyped = h => calls.Add("untyped");
			Action<TestMessageHandle> typedB = h => calls.Add("typedB");

			messenger.onMessageCompleted += typedA;
			Assert.DoesNotThrow(() => ((IWeblinkMessenger)messenger).onMessageCompleted += untyped);
			Assert.DoesNotThrow(() => messenger.onMessageCompleted += typedB);

			messenger.Complete(messenger.SendRequest(new TestRequest()));
			CollectionAssert.AreEquivalent(new[] { "typedA", "untyped", "typedB" }, calls);
		}

		[Test]
		public void UntypedCompletedListenerCanBeRemoved()
		{
			int count = 0;
			Action<IWeblinkMessageHandle> untyped = h => count++;
			messenger.onMessageCompleted += h => { };

			((IWeblinkMessenger)messenger).onMessageCompleted += untyped;
			Assert.DoesNotThrow(() => ((IWeblinkMessenger)messenger).onMessageCompleted -= untyped);

			messenger.Complete(messenger.SendRequest(new TestRequest()));
			Assert.AreEqual(0, count);
		}

		[Test]
		public void UntypedFailedListenerReceivesHandle()
		{
			IWeblinkMessageHandle received = null;
			messenger.onMessageFailed += h => { };
			((IWeblinkMessenger)messenger).onMessageFailed += h => received = h;

			TestMessageHandle handle = messenger.SendRequest(new TestRequest());
			messenger.Fail(handle);

			Assert.AreSame(handle, received);
		}

		[Test]
		public void CallbackCanRemoveItselfWhileBeingInvoked()
		{
			SelfRemovingCallback selfRemoving = new SelfRemovingCallback(messenger);
			RecordingCallback afterwards = new RecordingCallback();
			messenger.RegisterCallback(selfRemoving);
			messenger.RegisterCallback(afterwards);

			Assert.DoesNotThrow(() => messenger.Complete(messenger.SendRequest(new TestRequest())));
			Assert.AreEqual(1, selfRemoving.invokeCount);
			Assert.AreEqual(1, afterwards.invokeCount, "Callbacks after the removed one should still be invoked.");

			messenger.Complete(messenger.SendRequest(new TestRequest()));
			Assert.AreEqual(1, selfRemoving.invokeCount, "The removed callback should not be invoked again.");
			Assert.AreEqual(2, afterwards.invokeCount);
		}

		[Test]
		public void CallbackRemovedByAnEarlierCallbackIsNotInvoked()
		{
			RemovingCallback remover = new RemovingCallback(messenger);
			RecordingCallback removed = new RecordingCallback();
			remover.toRemove = removed;
			messenger.RegisterCallback(remover);
			messenger.RegisterCallback(removed);

			messenger.Complete(messenger.SendRequest(new TestRequest()));
			Assert.AreEqual(0, removed.invokeCount, "A callback removed while invoking the callbacks should not be invoked anymore.");
		}

		[Test]
		public void CallbackCanRegisterAnotherWhileBeingInvoked()
		{
			RecordingCallback added = new RecordingCallback();
			messenger.RegisterCallback(new RegisteringCallback(messenger, added));

			Assert.DoesNotThrow(() => messenger.Complete(messenger.SendRequest(new TestRequest())));
			Assert.AreEqual(0, added.invokeCount, "A callback registered during invocation only applies to later messages.");

			messenger.Complete(messenger.SendRequest(new TestRequest()));
			Assert.AreEqual(1, added.invokeCount);
		}

		[Test]
		public void CallbackParametersAreBoundByTypeInAnyOrder()
		{
			ParameterCallback callback = new ParameterCallback();
			messenger.RegisterCallback(callback);

			TestRequest request = new TestRequest();
			TestMessageHandle handle = messenger.SendRequest(request);
			messenger.Complete(handle);

			Assert.AreSame(handle, callback.receivedHandle);
			Assert.AreSame(request, callback.receivedRequest);
			Assert.AreSame(handle.Response, callback.receivedResponse);
		}

		[Test]
		public void FailedCallbackReceivesNullResponse()
		{
			ParameterCallback callback = new ParameterCallback();
			messenger.RegisterCallback(callback);

			TestMessageHandle handle = messenger.SendRequest(new TestRequest());
			messenger.Fail(handle);

			Assert.AreSame(handle, callback.receivedHandle);
			Assert.IsNull(callback.receivedResponse);
		}

		[TestCase(typeof(UntypedTestRequest))]
		[TestCase(typeof(MismatchedTestRequest))]
		public void RequestWithoutValidResponseTypeIsRejected(Type requestType)
		{
			ITestRequest request = (ITestRequest)Activator.CreateInstance(requestType);

			Assert.Throws<WeblinkException>(() => messenger.SendRequest(request));
			Assert.AreEqual(0, messenger.Count);
		}

		[Test]
		public void CallbacksAreInvokedForTheirResponseTypeAndDerivedTypesOnly()
		{
			ResponseTypeCallbacks callbacks = new ResponseTypeCallbacks();
			messenger.RegisterCallback(callbacks);

			// The request declares the derived response type.
			messenger.Complete(messenger.SendRequest(new OverridingTestRequest()));
			CollectionAssert.AreEquivalent(new[] { nameof(TestResponse), nameof(DerivedTestResponse) }, callbacks.invoked);

			// The request declares the base response type.
			callbacks.invoked.Clear();
			messenger.Complete(messenger.SendRequest(new TestRequest()));
			CollectionAssert.AreEquivalent(new[] { nameof(TestResponse) }, callbacks.invoked);
		}

		[Test]
		public void ThrowingCallbackDoesNotPreventOtherCallbacksOrListeners()
		{
			ThrowingCallback throwing = new ThrowingCallback();
			RecordingCallback other = new RecordingCallback();
			int typedCount = 0;
			int untypedCount = 0;

			messenger.RegisterCallback(throwing);
			messenger.RegisterCallback(other);
			messenger.onMessageCompleted += h => throw new InvalidOperationException("Listener failure");
			messenger.onMessageCompleted += h => typedCount++;
			((IWeblinkMessenger)messenger).onMessageCompleted += h => untypedCount++;

			LogAssert.Expect(LogType.Exception, new Regex("Callback failure"));
			LogAssert.Expect(LogType.Exception, new Regex("Listener failure"));
			Assert.DoesNotThrow(() => messenger.Complete(messenger.SendRequest(new TestRequest())));

			Assert.AreEqual(1, throwing.laterMethodInvokeCount, "Later callback methods on the same object should still be invoked.");
			Assert.AreEqual(1, other.invokeCount, "Other callback objects should still be invoked.");
			Assert.AreEqual(1, typedCount, "Other listeners should still be notified.");
			Assert.AreEqual(1, untypedCount, "Untyped listeners should still be notified.");
		}

		[Test]
		public void EqualButDistinctRequestsArePendingSeparately()
		{
			EqualityTestRequest requestA = new EqualityTestRequest();
			EqualityTestRequest requestB = new EqualityTestRequest();

			TestMessageHandle handleA = messenger.SendRequest(requestA);
			TestMessageHandle handleB = messenger.SendRequest(requestB);

			Assert.AreNotSame(handleA, handleB);
			Assert.AreEqual(2, messenger.Count);
		}

		[Test]
		public void RequestIsFoundAfterItsHashCodeChanged()
		{
			EqualityTestRequest request = new EqualityTestRequest { hash = 1 };
			TestMessageHandle handle = messenger.SendRequest(request);
			request.hash = 2;

			Assert.IsTrue(messenger.IsPending(request));
			Assert.AreSame(handle, messenger.GetMessageHandle(request));
		}

		[Test]
		public void GetMessageHandleThrowsForRequestThatIsNotPending()
		{
			Assert.Throws<WeblinkException>(() => messenger.GetMessageHandle(new TestRequest()));
			Assert.IsFalse(messenger.TryGetMessageHandle(new TestRequest(), out TestMessageHandle handle));
			Assert.IsNull(handle);
		}

		[Test]
		public void PendingRequestsAreSelectedByHowLongTheyHaveBeenPending()
		{
			messenger.now = TimeSpan.FromSeconds(0);
			TestMessageHandle handleA = messenger.SendRequest(new TestRequest());
			messenger.now = TimeSpan.FromSeconds(5);
			TestMessageHandle handleB = messenger.SendRequest(new TestRequest());
			messenger.now = TimeSpan.FromSeconds(10);

			CollectionAssert.AreEquivalent(new[] { handleA }, messenger.PendingOlderThan(TimeSpan.FromSeconds(6)));
			CollectionAssert.AreEquivalent(new[] { handleA, handleB }, messenger.PendingOlderThan(TimeSpan.FromSeconds(5)));
			Assert.IsEmpty(messenger.PendingOlderThan(TimeSpan.FromSeconds(11)));

			messenger.Complete(handleA);
			CollectionAssert.AreEquivalent(new[] { handleB }, messenger.PendingOlderThan(TimeSpan.Zero));
		}

		private class ForeignRequest : IWeblinkRequest
		{ }
	}
}
