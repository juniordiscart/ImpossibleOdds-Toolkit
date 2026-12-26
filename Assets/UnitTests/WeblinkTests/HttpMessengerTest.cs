using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using ImpossibleOdds.Http;
using ImpossibleOdds.Weblink;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.Weblink
{
	/// <summary>
	/// Tests the lifetime of the web requests managed by the HttpMessenger.
	/// Requests target a local file, or a closed port on the loopback interface, so no external network is involved.
	/// </summary>
	public class HttpMessengerTest
	{
		public class TestHttpResponse : IHttpResponse
		{ }

		[HttpResponseType(typeof(TestHttpResponse))]
		public class TestHttpRequest : IHttpGetRequest
		{
			public TestHttpRequest(string url)
			{
				URL = url;
			}

			public string URL { get; }
		}

		public class UntypedHttpRequest : IHttpGetRequest
		{
			public string URL => "http://127.0.0.1:9/";
		}

		[HttpURLObject, HttpHeaderObject]
		public class UrlAndHeaderRequest : IHttpGetRequest
		{
			[HttpURLField("query")]
			public string query = "urlValue";

			[HttpHeaderField("header")]
			public string header = "headerValue";

			public string URL => "http://localhost/path";
		}

		/// <summary>
		/// Passes the URL through as-is, so the tests don't depend on serialization.
		/// </summary>
		private class PassThroughConfigurator : IHttpMessageConfigurator
		{
			public string GenerateRequestPostBody(IHttpPostRequest request) => string.Empty;
			public string GenerateRequestUrl(IHttpRequest request) => request.URL;
			public IDictionary GenerateRequestHeaders(IHttpRequest request) => null;
			public void ProcessResponseHeaders(IHttpResponse response, IDictionary headers) { }
			public void ProcessResponsePostBody(IHttpStructuredResponse response, string postBodyData) { }
		}

		private const string FileContent = "Weblink test content";
		private const double TimeoutSeconds = 10;

		// Nothing listens on the discard port on the loopback interface, so the request stays in flight or gets refused.
		private const string UnreachableUrl = "http://127.0.0.1:9/";

		private HttpMessenger messenger;
		private string existingFileUrl;
		private string missingFileUrl;
		private string tempDirectory;

		[SetUp]
		public void SetUp()
		{
			messenger = new HttpMessenger(new PassThroughConfigurator());

			tempDirectory = Path.Combine(Application.temporaryCachePath, "WeblinkTests_" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(tempDirectory);
			string existingFile = Path.Combine(tempDirectory, "content.txt");
			File.WriteAllText(existingFile, FileContent);

			existingFileUrl = new Uri(existingFile).AbsoluteUri;
			missingFileUrl = new Uri(Path.Combine(tempDirectory, "missing.txt")).AbsoluteUri;
		}

		[TearDown]
		public void TearDown()
		{
			messenger.StopAll();
			if (Directory.Exists(tempDirectory))
			{
				Directory.Delete(tempDirectory, true);
			}
		}

		[UnityTest]
		public IEnumerator CompletedRequestIsAvailableDuringCallbacksAndDisposedAfterwards()
		{
			string textInCallback = null;
			messenger.onMessageCompleted += h => textInCallback = h.WebRequest.downloadHandler.text;

			HttpMessageHandle handle = messenger.SendRequest(new TestHttpRequest(existingFileUrl));
			yield return WaitUntilDone(handle);

			Assert.AreEqual(FileContent, textInCallback, "The web request should still be usable while listeners are notified.");
			Assert.IsNull(handle.WebRequest, "The web request should be disposed after the listeners are notified.");
			Assert.IsFalse(handle.IsError);
			Assert.IsFalse(handle.IsStopped);
			Assert.IsInstanceOf<TestHttpResponse>(handle.Response);
		}

		[UnityTest]
		public IEnumerator FailedRequestIsDisposedAndKeepsItsOutcome()
		{
			bool webRequestAvailableInCallback = false;
			int failedCount = 0;
			messenger.onMessageFailed += h =>
			{
				failedCount++;
				webRequestAvailableInCallback = h.WebRequest != null;
			};

			HttpMessageHandle handle = messenger.SendRequest(new TestHttpRequest(missingFileUrl));
			yield return WaitUntilDone(handle);

			Assert.AreEqual(1, failedCount);
			Assert.IsTrue(webRequestAvailableInCallback);
			Assert.IsNull(handle.WebRequest, "The web request of a failed message should be disposed too.");
			Assert.IsTrue(handle.IsError, "The error state should remain available after disposal.");
			Assert.IsFalse(string.IsNullOrEmpty(handle.Error));
			Assert.IsNull(handle.Response);
		}

		[UnityTest]
		public IEnumerator StoppedRequestIsAbortedDisposedAndDoneWithoutNotifying()
		{
			int eventCount = 0;
			messenger.onMessageCompleted += h => eventCount++;
			messenger.onMessageFailed += h => eventCount++;

			TestHttpRequest request = new TestHttpRequest(UnreachableUrl);
			HttpMessageHandle handle = messenger.SendRequest(request);
			messenger.Stop(request);

			Assert.IsFalse(messenger.IsPending(request));
			Assert.IsTrue(handle.IsStopped);
			Assert.IsTrue(handle.IsDone);
			Assert.IsFalse(((IEnumerator)handle).MoveNext(), "A coroutine waiting on a stopped handle should continue.");
			Assert.IsFalse(handle.IsError);
			Assert.IsNull(handle.WebRequest);

			// Give a late completion of the aborted request the chance to surface.
			yield return WaitFrames(10);
			Assert.AreEqual(0, eventCount);
		}

		[UnityTest]
		public IEnumerator StopAllStopsAndDisposesEveryPendingRequest()
		{
			HttpMessageHandle handleA = messenger.SendRequest(new TestHttpRequest(UnreachableUrl));
			HttpMessageHandle handleB = messenger.SendRequest(new TestHttpRequest(UnreachableUrl));
			messenger.StopAll();

			Assert.AreEqual(0, messenger.Count);
			Assert.IsTrue(handleA.IsStopped && handleB.IsStopped);
			Assert.IsNull(handleA.WebRequest);
			Assert.IsNull(handleB.WebRequest);
			yield return null;
		}

		[UnityTest]
		public IEnumerator RequestSentAgainAfterStopIsOnlyCompletedByItsOwnWebRequest()
		{
			int completedCount = 0;
			HttpMessageHandle completedHandle = null;
			messenger.onMessageCompleted += h =>
			{
				completedCount++;
				completedHandle = h;
			};

			TestHttpRequest request = new TestHttpRequest(existingFileUrl);
			HttpMessageHandle stoppedHandle = messenger.SendRequest(request);
			messenger.Stop(request);
			HttpMessageHandle resentHandle = messenger.SendRequest(request);

			Assert.AreNotSame(stoppedHandle, resentHandle);
			yield return WaitUntilDone(resentHandle);
			yield return WaitFrames(5);

			Assert.AreEqual(1, completedCount);
			Assert.AreSame(resentHandle, completedHandle);
			Assert.IsTrue(stoppedHandle.IsStopped);
			Assert.IsNull(stoppedHandle.Response);
			Assert.IsInstanceOf<TestHttpResponse>(resentHandle.Response);
		}

		[Test]
		public void SendingRequestWithoutResponseTypeFailsBeforeSending()
		{
			Assert.Throws<WeblinkException>(() => messenger.SendRequest(new UntypedHttpRequest()));
			Assert.AreEqual(0, messenger.Count);
		}

		[Test]
		public void UrlFieldsGoInTheUrlAndHeaderFieldsInTheHeaders()
		{
			HttpMessenger.DefaultMessageConfigurator configurator = new HttpMessenger.DefaultMessageConfigurator();
			UrlAndHeaderRequest request = new UrlAndHeaderRequest();

			string url = configurator.GenerateRequestUrl(request);
			StringAssert.Contains("query=urlValue", url);
			StringAssert.DoesNotContain("header", url);

			IDictionary headers = configurator.GenerateRequestHeaders(request);
			Assert.AreEqual("headerValue", headers["header"]);
			Assert.IsFalse(headers.Contains("query"));
		}

		private static IEnumerator WaitUntilDone(HttpMessageHandle handle)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			while (!handle.IsDone)
			{
				if (stopwatch.Elapsed.TotalSeconds > TimeoutSeconds)
				{
					Assert.Fail("The request did not complete within {0} seconds.", TimeoutSeconds);
				}

				yield return null;
			}
		}

		private static IEnumerator WaitFrames(int count)
		{
			for (int i = 0; i < count; ++i)
			{
				yield return null;
			}
		}
	}
}
