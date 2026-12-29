using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using ExitGames.Client.Photon;
using ImpossibleOdds.Http;
using ImpossibleOdds.Photon.WebRpc;
using ImpossibleOdds.Runnables;
using NUnit.Framework;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.Photon.WebRpc
{
	/// <summary>
	/// Tests the WebRpcMessenger without a Photon connection: pending calls are added directly,
	/// and responses are fed to the messenger as Photon would deliver them.
	/// </summary>
	public class WebRpcMessengerTest
	{
		[WebRpcObject]
		public class TestResponse : IWebRpcResponse
		{
			[WebRpcField("success")]
			public bool success = false;

			[WebRpcField("value")]
			public int value = 0;

			public bool IsSuccess => success;
		}

		[WebRpcObject]
		public class ThrowingResponse : IWebRpcResponse
		{
			public bool IsSuccess => true;

			[OnWebRpcDeserialized]
			private void OnDeserialized()
			{
				throw new InvalidOperationException("Response processing failure");
			}
		}

		[WebRpcObject]
		[WebRpcResponseType(typeof(TestResponse))]
		public class TestRequest : IWebRpcRequest
		{
			public string UriPath => "test";
			public bool UseAuthCookie => false;
			public bool UseEncryption => false;
		}

		[WebRpcObject]
		[WebRpcResponseType(typeof(ThrowingResponse))]
		public class ThrowingRequest : IWebRpcRequest
		{
			public string UriPath => "test";
			public bool UseAuthCookie => false;
			public bool UseEncryption => false;
		}

		[WebRpcArray]
		public class LeaderboardUpdateEntry
		{
			[WebRpcIndex(0)]
			public int score = 1023;
			[WebRpcIndex(1)]
			public float[] checkpoints = { 13.5f };
		}

		/// <summary>
		/// The leaderboard request of the WebRPC documentation: URL and body members on a single request.
		/// </summary>
		[WebRpcObject]
		[WebRpcResponseType(typeof(TestResponse))]
		public class DocumentedLeaderboardRequest : IWebRpcRequest
		{
			[WebRpcUrlField("admin")]
			public bool isAdmin = false;
			[WebRpcUrlField("v")]
			public string apiVersion = "1.0";

			[WebRpcField("lbId")]
			public string leaderboardID = "f6675658";
			[WebRpcField("update")]
			public LeaderboardUpdateEntry updateEntry = new LeaderboardUpdateEntry();
			[WebRpcField("force")]
			public bool forceUpdate = false;

			public string UriPath => "webrpc/updateleaderboard.php";
			public bool UseAuthCookie => isAdmin;
			public bool UseEncryption => true;
		}

		[WebRpcObject]
		[WebRpcResponseType(typeof(TestResponse))]
		public class PathRequest : IWebRpcRequest
		{
			public PathRequest(string uriPath)
			{
				UriPath = uriPath;
			}

			public string UriPath { get; }
			public bool UseAuthCookie => false;
			public bool UseEncryption => false;
		}

		private class TestableMessenger : WebRpcMessenger
		{
			public TestableMessenger(LoadBalancingClient client)
				: base(client)
			{ }

			public TestableMessenger(LoadBalancingClient client, IWebRpcMessageConfigurator configurator)
				: base(client, configurator)
			{ }

			public void AddPending(WebRpcMessageHandle handle)
			{
				AddPendingRequest(handle);
			}
		}

		private class ThrowingIdConfigurator : WebRpcMessenger.DefaultMessageConfigurator
		{
			public override object GetResponseId(IDictionary responseData)
			{
				throw new InvalidOperationException("Response id failure");
			}
		}

		private const string ResponseIdKey = WebRpcMessenger.DefaultMessageConfigurator.DefaultResponseIdKey;

		private LoadBalancingClient client;
		private TestableMessenger messenger;
		private int completedCount;
		private int failedCount;

		[SetUp]
		public void SetUp()
		{
			client = new LoadBalancingClient();
			CreateMessenger(new TestableMessenger(client));
		}

		[TearDown]
		public void TearDown()
		{
			messenger.Dispose();
		}

		[Test]
		public void SuccessfulResponseCompletesAndKeepsResultCode()
		{
			WebRpcMessageHandle handle = AddPending(new TestRequest(), "id1");

			Respond(new Dictionary<string, object> { { ResponseIdKey, "id1" }, { "success", true }, { "value", 42 } }, resultCode: 0, message: "ok");

			Assert.AreEqual(1, completedCount);
			Assert.AreEqual(0, failedCount);
			Assert.IsTrue(handle.IsDone);
			Assert.AreEqual(42, ((TestResponse)handle.Response).value);
			Assert.AreEqual(0, handle.ResultCode);
			Assert.AreEqual("ok", handle.DebugMessage);
		}

		[Test]
		public void UnsuccessfulResponseFailsAndKeepsResultCode()
		{
			WebRpcMessageHandle handle = AddPending(new TestRequest(), "id1");

			Respond(new Dictionary<string, object> { { ResponseIdKey, "id1" }, { "success", false } }, resultCode: 3);

			Assert.AreEqual(0, completedCount);
			Assert.AreEqual(1, failedCount);
			Assert.AreEqual(3, handle.ResultCode);
		}

		[Test]
		public void ResponseProcessingFailureFailsTheHandle()
		{
			LogAssert.Expect(LogType.Exception, new Regex("Response processing failure"));
			WebRpcMessageHandle handle = AddPending(new ThrowingRequest(), "id1");

			Assert.DoesNotThrow(() => Respond(new Dictionary<string, object> { { ResponseIdKey, "id1" } }, resultCode: 0, message: "msg"));

			Assert.IsTrue(handle.IsDone, "A call whose response can't be processed should not stay pending forever.");
			Assert.IsNotNull(handle.ProcessingException);
			Assert.AreEqual(typeof(InvalidOperationException), handle.ProcessingException.GetBaseException().GetType());
			Assert.IsNull(handle.Response);
			Assert.AreEqual("msg", handle.DebugMessage);
			Assert.AreEqual(0, completedCount);
			Assert.AreEqual(1, failedCount);
			Assert.AreEqual(0, messenger.Count);
		}

		[Test]
		public void ConfiguratorFailureDoesNotEscapeToPhoton()
		{
			LogAssert.Expect(LogType.Exception, new Regex("Response id failure"));
			messenger.Dispose();
			CreateMessenger(new TestableMessenger(client, new ThrowingIdConfigurator()));

			Assert.DoesNotThrow(() => Respond(new Dictionary<string, object> { { ResponseIdKey, "id1" } }));
		}

		[TestCase((short)-3)]
		[TestCase((short)ErrorCode.ExternalHttpCallFailed)]
		public void ErrorReturnCodeRaisesWebRpcError(short returnCode)
		{
			LogAssert.Expect(LogType.Error, new Regex("A WebRPC call failed"));
			OperationResponse reported = null;
			messenger.onWebRpcError += r => reported = r;
			TestRequest request = new TestRequest();
			WebRpcMessageHandle handle = AddPending(request, "id1");

			OperationResponse response = Respond(new Dictionary<string, object> { { ResponseIdKey, "id1" } }, returnCode: returnCode);

			Assert.AreSame(response, reported);
			// Photon doesn't say which call failed, so the call can't be failed and remains pending.
			Assert.IsTrue(messenger.IsPending(request));
			Assert.IsFalse(handle.IsDone);
			Assert.AreEqual(0, completedCount + failedCount);
		}

		[Test]
		public void ThrowingErrorListenerDoesNotEscapeOrStopOthers()
		{
			LogAssert.Expect(LogType.Error, new Regex("A WebRPC call failed"));
			LogAssert.Expect(LogType.Exception, new Regex("Listener failure"));
			bool secondCalled = false;
			messenger.onWebRpcError += r => throw new InvalidOperationException("Listener failure");
			messenger.onWebRpcError += r => secondCalled = true;

			Assert.DoesNotThrow(() => Respond(null, returnCode: -3));
			Assert.IsTrue(secondCalled);
		}

		[Test]
		public void ResponseForAStoppedCallIsIgnored()
		{
			TestRequest request = new TestRequest();
			WebRpcMessageHandle handle = AddPending(request, "id1");
			messenger.Stop(request);

			Respond(new Dictionary<string, object> { { ResponseIdKey, "id1" }, { "success", true } });

			Assert.IsTrue(handle.IsStopped);
			Assert.IsNull(handle.Response);
			Assert.AreEqual(0, completedCount + failedCount);
		}

		[TestCase("unknown")]
		[TestCase(null)]
		public void ResponseThatMatchesNoCallLeavesThePendingCallAlone(string responseId)
		{
			TestRequest request = new TestRequest();
			WebRpcMessageHandle handle = AddPending(request, "id1");
			Dictionary<string, object> parameters = new Dictionary<string, object> { { "success", true } };
			if (responseId != null)
			{
				parameters[ResponseIdKey] = responseId;
			}

			Respond(parameters);

			Assert.IsTrue(messenger.IsPending(request));
			Assert.IsFalse(handle.IsDone);
			Assert.AreEqual(0, completedCount + failedCount);
		}

		[Test]
		public void CustomIdentifierKeysAreUsedToMatchResponses()
		{
			WebRpcMessenger.DefaultMessageConfigurator configurator = new WebRpcMessenger.DefaultMessageConfigurator("MyRequestKey", "MyResponseKey");
			messenger.Dispose();
			CreateMessenger(new TestableMessenger(client, configurator));

			Dictionary<string, object> body = new Dictionary<string, object>();
			object id = configurator.GenerateAndApplyId(body);
			CollectionAssert.AreEquivalent(new[] { "MyRequestKey" }, body.Keys);

			WebRpcMessageHandle handle = AddPending(new TestRequest(), (string)id);

			// The default response key is no longer looked at.
			Respond(new Dictionary<string, object> { { ResponseIdKey, id }, { "success", true } });
			Assert.IsFalse(handle.IsDone);

			Respond(new Dictionary<string, object> { { "MyResponseKey", id }, { "success", true } });
			Assert.IsTrue(handle.IsDone);
			Assert.AreEqual(1, completedCount);
		}

		[Test]
		public void GeneratedIdLengthCanBeChangedDownToTheMinimum()
		{
			WebRpcMessenger.DefaultMessageConfigurator configurator = new WebRpcMessenger.DefaultMessageConfigurator();

			Assert.Throws<ArgumentOutOfRangeException>(() => configurator.GeneratedIdLength = WebRpcMessenger.DefaultMessageConfigurator.MinimumIdLength - 1);
			Assert.AreEqual(WebRpcMessenger.DefaultMessageConfigurator.DefaultIdLength, configurator.GeneratedIdLength);

			configurator.GeneratedIdLength = WebRpcMessenger.DefaultMessageConfigurator.MinimumIdLength;
			object id = configurator.GenerateAndApplyId(new Dictionary<string, object>());
			Assert.AreEqual(WebRpcMessenger.DefaultMessageConfigurator.MinimumIdLength, ((string)id).Length);
		}

		[Test]
		public void ConfiguratorCannotBeSwitchedWhileCallsArePending()
		{
			IWebRpcMessageConfigurator original = messenger.MessageConfigurator;
			TestRequest request = new TestRequest();
			AddPending(request, "id1");

			Assert.Throws<WebRpcException>(() => messenger.MessageConfigurator = new WebRpcMessenger.DefaultMessageConfigurator());
			Assert.AreSame(original, messenger.MessageConfigurator);

			messenger.Stop(request);
			WebRpcMessenger.DefaultMessageConfigurator replacement = new WebRpcMessenger.DefaultMessageConfigurator();
			messenger.MessageConfigurator = replacement;
			Assert.AreSame(replacement, messenger.MessageConfigurator);
		}

		[Test]
		public void UrlParametersGoInTheUriAndBodyMembersInTheBody()
		{
			WebRpcMessenger.DefaultMessageConfigurator configurator = new WebRpcMessenger.DefaultMessageConfigurator();
			DocumentedLeaderboardRequest request = new DocumentedLeaderboardRequest();

			string uri = configurator.GenerateRequestUri(request);
			StringAssert.StartsWith("webrpc/updateleaderboard.php?", uri);
			CollectionAssert.AreEquivalent(
				new Dictionary<string, string> { { "admin", "False" }, { "v", "1.0" } },
				UrlUtilities.ExtractUrlQueryParameters(uri));

			IDictionary body = configurator.GenerateRequestBody(request);
			CollectionAssert.AreEquivalent(new[] { "lbId", "update", "force" }, body.Keys);
			Assert.AreEqual("f6675658", body["lbId"]);
			Assert.AreEqual(false, body["force"]);
			CollectionAssert.AreEqual(new object[] { 1023, new object[] { 13.5f } }, (IList)body["update"]);
		}

		[TestCase(null)]
		[TestCase("")]
		public void RequestWithoutUriPathIsRejected(string uriPath)
		{
			Assert.Throws<WebRpcException>(() => new WebRpcMessenger.DefaultMessageConfigurator().GenerateRequestUri(new PathRequest(uriPath)));
		}

		[Test]
		public void DisposeStopsPendingCalls()
		{
			WebRpcMessageHandle handle = AddPending(new TestRequest(), "id1");

			messenger.Dispose();

			Assert.IsTrue(handle.IsStopped);
			Assert.IsTrue(handle.IsDone);
			Assert.AreEqual(0, messenger.Count);
			Assert.AreEqual(0, completedCount + failedCount);
		}

		[Test]
		public void GeneratingIdsLeavesUnityRandomUntouched()
		{
			WebRpcMessenger.DefaultMessageConfigurator configurator = new WebRpcMessenger.DefaultMessageConfigurator();
			UnityEngine.Random.InitState(1234);
			UnityEngine.Random.State before = UnityEngine.Random.state;

			HashSet<object> ids = new HashSet<object>();
			for (int i = 0; i < 100; ++i)
			{
				Dictionary<string, object> body = new Dictionary<string, object>();
				object id = configurator.GenerateAndApplyId(body);
				Assert.AreEqual(configurator.GeneratedIdLength, ((string)id).Length);
				Assert.AreEqual(id, body[WebRpcMessenger.DefaultMessageConfigurator.DefaultRequestIdKey]);
				ids.Add(id);
			}

			Assert.AreEqual(before, UnityEngine.Random.state);
			Assert.AreEqual(100, ids.Count);
		}

		[Test]
		public void TimeoutStaysOffWhenItCannotBeTicked()
		{
			// Outside Play Mode, the global runner can't be created.
			Assert.Throws<RunnablesException>(() => messenger.Timeout = TimeSpan.FromSeconds(10));
			Assert.AreEqual(TimeSpan.Zero, messenger.Timeout);
		}

		[Test]
		public void SendingWhileOnNameServerIsRejected()
		{
			client.State = ClientState.ConnectedToNameServer;
			typeof(LoadBalancingClient).GetProperty(nameof(LoadBalancingClient.Server), BindingFlags.Instance | BindingFlags.Public)
				.SetValue(client, ServerConnection.NameServer);
			Assert.IsTrue(client.IsConnectedAndReady);

			WebRpcException e = Assert.Throws<WebRpcException>(() => messenger.SendRequest(new TestRequest()));
			StringAssert.Contains("Name Server", e.Message);
			Assert.AreEqual(0, messenger.Count);
		}

		[Test]
		public void ResendingAPendingRequestReturnsItsHandleWhileDisconnected()
		{
			// Nothing is sent for a request that is already pending, so the connection doesn't matter.
			TestRequest request = new TestRequest();
			WebRpcMessageHandle handle = AddPending(request, "id1");
			Assert.IsFalse(client.IsConnectedAndReady);

			Assert.AreSame(handle, messenger.SendRequest(request));
			Assert.AreEqual(1, messenger.Count);
			Assert.Throws<WebRpcException>(() => messenger.SendRequest(new TestRequest()), "A request that isn't pending still needs a connection.");
		}

		private void CreateMessenger(TestableMessenger newMessenger)
		{
			messenger = newMessenger;
			completedCount = 0;
			failedCount = 0;
			messenger.onMessageCompleted += h => completedCount++;
			messenger.onMessageFailed += h => failedCount++;
		}

		private WebRpcMessageHandle AddPending(IWebRpcRequest request, string id)
		{
			WebRpcMessageHandle handle = new WebRpcMessageHandle(request, id);
			messenger.AddPending(handle);
			return handle;
		}

		private OperationResponse Respond(Dictionary<string, object> parameters, short returnCode = ErrorCode.Ok, byte resultCode = 0, string message = null)
		{
			ParameterDictionary operationParameters = new ParameterDictionary();
			operationParameters.Add(ParameterCode.UriPath, (object)"test");
			operationParameters.Add(ParameterCode.WebRpcReturnCode, (object)resultCode);

			if (parameters != null)
			{
				// Photon delivers received values as plain objects: the typed Add overloads would wrap them.
				operationParameters.Add(ParameterCode.WebRpcParameters, (object)parameters);
			}

			if (message != null)
			{
				operationParameters.Add(ParameterCode.WebRpcReturnMessage, (object)message);
			}

			OperationResponse response = new OperationResponse
			{
				OperationCode = OperationCode.WebRpc,
				ReturnCode = returnCode,
				Parameters = operationParameters
			};

			((IWebRpcCallback)messenger).OnWebRpcResponse(response);
			return response;
		}
	}
}
