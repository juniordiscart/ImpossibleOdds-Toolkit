using System;
using System.Collections.Generic;
using ImpossibleOdds.Weblink;
using NUnit.Framework;

namespace Tests.Weblink
{
	// Minimal concrete implementations of the Weblink framework, used to test the base messenger
	// and utilities without any network or Unity dependency.

	public sealed class TestResponseTypeAttribute : WeblinkResponseAttribute
	{
		public TestResponseTypeAttribute(Type responseType)
		: base(responseType)
		{ }
	}

	public sealed class OtherResponseTypeAttribute : WeblinkResponseAttribute
	{
		public OtherResponseTypeAttribute(Type responseType)
		: base(responseType)
		{ }
	}

	public sealed class TestResponseCallbackAttribute : WeblinkResponseCallbackAttribute
	{
		public TestResponseCallbackAttribute(Type responseType)
		: base(responseType)
		{ }
	}

	public class TestResponse : IWeblinkResponse
	{ }

	public class DerivedTestResponse : TestResponse
	{ }

	public class OtherResponse : IWeblinkResponse
	{ }

	public abstract class AbstractTestResponse : IWeblinkResponse
	{ }

	public interface ITestRequest : IWeblinkRequest
	{ }

	[TestResponseType(typeof(TestResponse))]
	public class TestRequest : ITestRequest
	{ }

	public class InheritingTestRequest : TestRequest
	{ }

	[TestResponseType(typeof(DerivedTestResponse))]
	public class OverridingTestRequest : TestRequest
	{ }

	[TestResponseType(typeof(TestResponse))]
	[OtherResponseType(typeof(OtherResponse))]
	public class DualTestRequest : ITestRequest
	{ }

	[OtherResponseType(typeof(OtherResponse))]
	public class OtherOnlyTestRequest : ITestRequest
	{ }

	public class UntypedTestRequest : ITestRequest
	{ }

	/// <summary>
	/// Defines a response type that isn't the messenger's type of response.
	/// </summary>
	[TestResponseType(typeof(OtherResponse))]
	public class MismatchedTestRequest : ITestRequest
	{ }

	/// <summary>
	/// Request of which all instances are equal, and of which the hash code can change while pending.
	/// </summary>
	[TestResponseType(typeof(TestResponse))]
	public class EqualityTestRequest : ITestRequest
	{
		public int hash;

		public override bool Equals(object obj) => obj is EqualityTestRequest;
		public override int GetHashCode() => hash;
	}

	public class TestMessageHandle : IWeblinkMessageHandle<ITestRequest, TestResponse>
	{
		public TestMessageHandle(ITestRequest request)
		{
			Request = request;
		}

		public ITestRequest Request { get; }

		public TestResponse Response { get; set; }

		public bool IsDone => (Response != null) || IsStopped;

		public bool IsStopped { get; set; }

		public object Current => null;

		IWeblinkRequest IWeblinkMessageHandle.Request => Request;

		IWeblinkResponse IWeblinkMessageHandle.Response => Response;

		public bool MoveNext()
		{
			return !IsDone;
		}

		public void Reset()
		{ }
	}

	/// <summary>
	/// Messenger that keeps requests pending until the test completes or fails them explicitly.
	/// </summary>
	public class TestMessenger : WeblinkMessenger<ITestRequest, TestResponse, TestMessageHandle, TestResponseTypeAttribute, TestResponseCallbackAttribute>
	{
		public readonly List<ITestRequest> removedRequests = new List<ITestRequest>();
		public readonly List<TestMessageHandle> stoppedHandles = new List<TestMessageHandle>();
		public TimeSpan now = TimeSpan.Zero;

		public List<TestMessageHandle> PendingOlderThan(TimeSpan age) => GetPendingRequestsOlderThan(age);

		protected override TimeSpan GetTime() => now;

		public override TestMessageHandle SendRequest(ITestRequest request)
		{
			if (IsPending(request))
			{
				return GetMessageHandle(request);
			}

			TestMessageHandle handle = new TestMessageHandle(request);
			AddPendingRequest(handle);
			return handle;
		}

		public void Complete(TestMessageHandle handle)
		{
			RemovePendingRequest(handle);
			handle.Response = InstantiateResponse(handle);
			HandleCompleted(handle);
		}

		public void Fail(TestMessageHandle handle)
		{
			RemovePendingRequest(handle);
			HandleFailed(handle);
		}

		protected override void RemovePendingRequest(ITestRequest request)
		{
			removedRequests.Add(request);
			base.RemovePendingRequest(request);
		}

		protected override void HandleStopped(TestMessageHandle handle)
		{
			// The handle must no longer be pending by the time it is reported as stopped.
			Assert.IsFalse(IsPending(handle.Request));
			stoppedHandles.Add(handle);
			handle.IsStopped = true;
		}
	}
}
