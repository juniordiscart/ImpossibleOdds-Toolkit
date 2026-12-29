using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using ImpossibleOdds.Http;
using ImpossibleOdds.Weblink;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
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

		[HttpResponseType(typeof(TestHttpResponse))]
		public class PlainGetRequest : IHttpGetRequest
		{
			public string URL => UnreachableUrl;
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class TextureRequest : IHttpGetTextureRequest
		{
			public string URL => UnreachableUrl;
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class AudioClipRequest : IHttpGetAudioClipRequest
		{
			public string URL => UnreachableUrl;
			public AudioType AudioType => AudioType.WAV;
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class AssetBundleRequest : IHttpGetAssetBundleRequest
		{
			public string URL => UnreachableUrl;
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class PostRequest : IHttpPostRequest
		{
			public string URL => UnreachableUrl;
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class PutStringRequest : IHttpPutStringRequest
		{
			public string URL => UnreachableUrl;
			public string PutData => "<config value=\"ä\"/>";
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class PutBinaryRequest : IHttpPutBinaryRequest
		{
			public string URL => UnreachableUrl;
			public byte[] PutData => new byte[] { 0, 1, 2, 255 };
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class TestDeleteRequest : IHttpDeleteRequest
		{
			public string URL => UnreachableUrl;
		}

		/// <summary>
		/// Implements only the base request interface, which doesn't say how the request should be sent.
		/// </summary>
		[HttpResponseType(typeof(TestHttpResponse))]
		public class UnmappedRequest : IHttpRequest
		{
			public string URL => UnreachableUrl;
		}

		[HttpResponseType(typeof(TestHttpResponse))]
		public class TestMultiPartRequest : IHttpMultiPartPostRequest
		{
			public List<IMultipartFormSection> sections = new List<IMultipartFormSection>()
			{
				new MultipartFormDataSection("field", "value"),
				new MultipartFormFileSection("file", new byte[] { 1, 2, 3 }, "file.bin", "application/octet-stream")
			};

			public string URL => UnreachableUrl;

			public IEnumerable<IMultipartFormSection> FormSections => sections;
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

		private static IEnumerable<TestCaseData> RequestTypeCases()
		{
			yield return new TestCaseData(typeof(PlainGetRequest), UnityWebRequest.kHttpVerbGET, typeof(DownloadHandlerBuffer));
			yield return new TestCaseData(typeof(TextureRequest), UnityWebRequest.kHttpVerbGET, typeof(DownloadHandlerTexture));
			yield return new TestCaseData(typeof(AudioClipRequest), UnityWebRequest.kHttpVerbGET, typeof(DownloadHandlerAudioClip));
			yield return new TestCaseData(typeof(AssetBundleRequest), UnityWebRequest.kHttpVerbGET, typeof(DownloadHandlerAssetBundle));
			yield return new TestCaseData(typeof(PostRequest), UnityWebRequest.kHttpVerbPOST, typeof(DownloadHandlerBuffer));
			yield return new TestCaseData(typeof(TestMultiPartRequest), UnityWebRequest.kHttpVerbPOST, typeof(DownloadHandlerBuffer));
			yield return new TestCaseData(typeof(PutStringRequest), UnityWebRequest.kHttpVerbPUT, typeof(DownloadHandlerBuffer));
			yield return new TestCaseData(typeof(PutBinaryRequest), UnityWebRequest.kHttpVerbPUT, typeof(DownloadHandlerBuffer));
			// Unity's own DELETE request has no download handler, which would lose the response body.
			yield return new TestCaseData(typeof(TestDeleteRequest), UnityWebRequest.kHttpVerbDELETE, typeof(DownloadHandlerBuffer));
		}

		[TestCaseSource(nameof(RequestTypeCases))]
		public void RequestInterfaceDeterminesMethodAndResponseHandling(Type requestType, string expectedMethod, Type expectedDownloadHandler)
		{
			HttpMessageHandle handle = messenger.SendRequest((IHttpRequest)Activator.CreateInstance(requestType));

			Assert.AreEqual(expectedMethod, handle.WebRequest.method);
			Assert.AreEqual(expectedDownloadHandler, handle.WebRequest.downloadHandler.GetType());
		}

		[Test]
		public void UnmappedRequestTypeIsRejected()
		{
			UnmappedRequest request = new UnmappedRequest();

			Assert.Throws<HttpException>(() => messenger.SendRequest(request));
			Assert.IsFalse(messenger.IsPending(request));
		}

		[Test]
		public void PutDataIsUploadedAsIs()
		{
			PutStringRequest stringRequest = new PutStringRequest();
			HttpMessageHandle stringHandle = messenger.SendRequest(stringRequest);
			CollectionAssert.AreEqual(Encoding.UTF8.GetBytes(stringRequest.PutData), stringHandle.WebRequest.uploadHandler.data);

			PutBinaryRequest binaryRequest = new PutBinaryRequest();
			HttpMessageHandle binaryHandle = messenger.SendRequest(binaryRequest);
			CollectionAssert.AreEqual(binaryRequest.PutData, binaryHandle.WebRequest.uploadHandler.data);
		}

		[Test]
		public void MultiPartRequestIsSentAsMultipartFormData()
		{
			HttpMessageHandle handle = messenger.SendRequest(new TestMultiPartRequest());

			Assert.IsNotNull(handle.WebRequest.uploadHandler);
			StringAssert.StartsWith("multipart/form-data", handle.WebRequest.uploadHandler.contentType);
		}

		[Test]
		public void MultiPartRequestWithoutFormSectionsFailsBeforeSending()
		{
			TestMultiPartRequest request = new TestMultiPartRequest() { sections = null };

			Assert.Throws<HttpException>(() => messenger.SendRequest(request));
			Assert.IsFalse(messenger.IsPending(request));
		}

		[Test]
		public void SendingRequestWithoutResponseTypeFailsBeforeSending()
		{
			Assert.Throws<WeblinkException>(() => messenger.SendRequest(new UntypedHttpRequest()));
			Assert.AreEqual(0, messenger.Count);
		}

		[Test]
		public void SendingAPendingRequestAgainReturnsItsHandle()
		{
			TestHttpRequest request = new TestHttpRequest(UnreachableUrl);
			HttpMessageHandle first = messenger.SendRequest(request);
			HttpMessageHandle second = messenger.SendRequest(request);

			Assert.AreSame(first, second);
			Assert.AreEqual(1, messenger.Count);
		}

		[Test]
		public void ConfiguratorCannotBeSwitchedWhileRequestsArePending()
		{
			PassThroughConfigurator original = (PassThroughConfigurator)messenger.MessageConfigurator;
			TestHttpRequest request = new TestHttpRequest(UnreachableUrl);
			messenger.SendRequest(request);

			Assert.Throws<HttpException>(() => messenger.MessageConfigurator = new PassThroughConfigurator());
			Assert.AreSame(original, messenger.MessageConfigurator);

			messenger.Stop(request);
			PassThroughConfigurator replacement = new PassThroughConfigurator();
			messenger.MessageConfigurator = replacement;
			Assert.AreSame(replacement, messenger.MessageConfigurator);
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
