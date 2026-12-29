using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ImpossibleOdds.Http;
using ImpossibleOdds.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace Tests.Weblink
{
	/// <summary>
	/// Tests how the HttpMessenger builds requests with the default configurator, and how it handles responses that can't be processed.
	/// Requests target a local file, or a closed port on the loopback interface, so no external network is involved.
	/// </summary>
	public class HttpRequestProcessingTest
	{
		public class EmptyResponse : IHttpResponse
		{ }

		[HttpBodyObject]
		[HttpResponseType(typeof(EmptyResponse))]
		public class JsonPostRequest : IHttpPostRequest
		{
			[HttpBodyField("name")]
			public string name = "a b&c";

			[HttpBodyField("count")]
			public int count = 3;

			public string URL => UnreachableUrl;
		}

		[HttpHeaderObject]
		[HttpResponseType(typeof(EmptyResponse))]
		public class NullHeaderRequest : IHttpGetRequest
		{
			[HttpHeaderField("X-Null")]
			public string nullHeader = null;

			[HttpHeaderField("X-Set")]
			public string setHeader = "value";

			public string URL => UnreachableUrl;
		}

		[HttpBodyObject]
		public class StructuredResponse : IHttpStructuredResponse
		{
			[HttpBodyField("a")]
			public int a = 0;
		}

		[HttpResponseType(typeof(StructuredResponse))]
		public class StructuredRequest : IHttpGetRequest
		{
			public StructuredRequest(string url)
			{
				URL = url;
			}

			public string URL { get; }
		}

		public class ThrowingCustomResponse : IHttpCustomResponse
		{
			public void ProcessResponse(UnityWebRequest request)
			{
				throw new InvalidOperationException("Custom processing failure");
			}
		}

		[HttpResponseType(typeof(ThrowingCustomResponse))]
		public class CustomRequest : IHttpGetRequest
		{
			public CustomRequest(string url)
			{
				URL = url;
			}

			public string URL { get; }
		}

#pragma warning disable 0414 // The private members are only read through reflection.
		/// <summary>
		/// The leaderboard request of the HTTP documentation: URL, header and body members on a single request.
		/// The URL and header members need no HttpUrlObject or HttpHeaderObject marking on the class.
		/// </summary>
		[HttpBodyObject, HttpResponseType(typeof(EmptyResponse))]
		public class DocumentedLeaderboardRequest : IHttpPostRequest
		{
			[HttpUrlField("debug")]
			private bool includeDebugInfo = false;
			[HttpUrlField]
			private string platform = "steam";

			[HttpHeaderField]
			private string gameVersion = "v1.0";

			[HttpBodyField("LeaderboardId")]
			private string leaderboardID = "f6675658";
			[HttpBodyField("NrOfEntries")]
			private int nrOfEntries = 3;
			[HttpBodyField("Offset")]
			private int offset = 0;

			public string URL => "https://my.domain.com/getleaderboard.php";
		}
#pragma warning restore 0414

		[HttpResponseType(typeof(EmptyResponse))]
		public class NullUrlParameterRequest : IHttpGetRequest
		{
			[HttpUrlField("unset")]
			public string unset = null;
			[HttpUrlField("set")]
			public string set = "value";

			public string URL => "https://my.domain.com/path";
		}

		private class ThrowingHeaderConfigurator : HttpMessenger.DefaultMessageConfigurator
		{
			public override IDictionary GenerateRequestHeaders(IHttpRequest request)
			{
				throw new InvalidOperationException("Header failure");
			}
		}

		private const double TimeoutSeconds = 10;
		private const string UnreachableUrl = "http://127.0.0.1:9/";

		private HttpMessenger messenger;
		private string tempDirectory;
		private int completedCount;
		private int failedCount;

		[SetUp]
		public void SetUp()
		{
			messenger = new HttpMessenger();
			completedCount = 0;
			failedCount = 0;
			messenger.onMessageCompleted += h => completedCount++;
			messenger.onMessageFailed += h => failedCount++;

			tempDirectory = Path.Combine(Application.temporaryCachePath, "HttpProcessingTests_" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(tempDirectory);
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

		[Test]
		public void PostBodyIsSentAsRawJson()
		{
			HttpMessageHandle handle = messenger.SendRequest(new JsonPostRequest());
			UnityWebRequest webRequest = handle.WebRequest;

			Assert.IsNotNull(webRequest, "The request to the closed port should still be in flight.");
			Assert.AreEqual(UnityWebRequest.kHttpVerbPOST, webRequest.method);
			Assert.AreEqual(HttpMessenger.JsonContentType, webRequest.uploadHandler.contentType);
			Assert.AreEqual("{\"name\":\"a b&c\",\"count\":3}", Encoding.UTF8.GetString(webRequest.uploadHandler.data), "The body should be sent as-is, not URL-encoded.");
		}

		[Test]
		public void EachMemberIsPlacedInItsOwnPartOfTheRequest()
		{
			HttpMessenger.DefaultMessageConfigurator configurator = new HttpMessenger.DefaultMessageConfigurator();
			DocumentedLeaderboardRequest request = new DocumentedLeaderboardRequest();

			// URL parameters: named by the attribute, or by the member when it has no name.
			string url = configurator.GenerateRequestUrl(request);
			StringAssert.StartsWith("https://my.domain.com/getleaderboard.php?", url);
			CollectionAssert.AreEquivalent(
				new Dictionary<string, string> { { "debug", "False" }, { "platform", "steam" } },
				UrlUtilities.ExtractUrlQueryParameters(url));

			IDictionary headers = configurator.GenerateRequestHeaders(request);
			Assert.AreEqual(1, headers.Count);
			Assert.AreEqual("v1.0", headers["gameVersion"]);

			Assert.AreEqual("{\"LeaderboardId\":\"f6675658\",\"NrOfEntries\":3,\"Offset\":0}", configurator.GenerateRequestPostBody(request));
		}

		[Test]
		public void NullUrlParameterIsLeftOut()
		{
			string url = new HttpMessenger.DefaultMessageConfigurator().GenerateRequestUrl(new NullUrlParameterRequest());
			Assert.AreEqual("https://my.domain.com/path?set=value", url);
		}

		[Test]
		public void NullHeaderValueIsSkipped()
		{
			HttpMessageHandle handle = null;
			Assert.DoesNotThrow(() => handle = messenger.SendRequest(new NullHeaderRequest()));

			Assert.IsNull(handle.WebRequest.GetRequestHeader("X-Null"));
			Assert.AreEqual("value", handle.WebRequest.GetRequestHeader("X-Set"));
		}

		[Test]
		public void FailingHeaderGenerationLeavesNothingPending()
		{
			messenger = new HttpMessenger(new ThrowingHeaderConfigurator());

			Assert.Throws<InvalidOperationException>(() => messenger.SendRequest(new NullHeaderRequest()));
			Assert.AreEqual(0, messenger.Count);
		}

		[UnityTest]
		public IEnumerator StructuredResponseIsProcessed()
		{
			HttpMessageHandle handle = messenger.SendRequest(new StructuredRequest(WriteFile("valid.json", "{\"a\":5}")));
			yield return WaitUntilDone(handle);

			Assert.AreEqual(1, completedCount);
			Assert.AreEqual(0, failedCount);
			Assert.IsFalse(handle.IsError);
			Assert.IsNull(handle.ProcessingException);
			Assert.AreEqual(5, ((StructuredResponse)handle.Response).a);
		}

		[UnityTest]
		public IEnumerator MalformedStructuredResponseFailsTheRequest()
		{
			LogAssert.Expect(LogType.Exception, new Regex(nameof(JsonException)));

			HttpMessageHandle handle = null;
			Assert.DoesNotThrow(() => handle = messenger.SendRequest(new StructuredRequest(WriteFile("malformed.json", "{ not json"))));
			yield return WaitUntilDone(handle);

			Assert.AreEqual(0, completedCount);
			Assert.AreEqual(1, failedCount);
			Assert.IsTrue(handle.IsError);
			Assert.AreEqual(typeof(JsonException), handle.ProcessingException.GetType());
			Assert.IsFalse(string.IsNullOrEmpty(handle.Error));
			Assert.IsNull(handle.Response);
			Assert.IsNull(handle.WebRequest, "The web request should be disposed after a processing failure too.");
			Assert.AreEqual(0, messenger.Count);
		}

		[UnityTest]
		public IEnumerator ThrowingCustomResponseFailsTheRequest()
		{
			LogAssert.Expect(LogType.Exception, new Regex("Custom processing failure"));

			HttpMessageHandle handle = messenger.SendRequest(new CustomRequest(WriteFile("custom.bin", "data")));
			yield return WaitUntilDone(handle);

			Assert.AreEqual(0, completedCount);
			Assert.AreEqual(1, failedCount);
			Assert.IsTrue(handle.IsError);
			Assert.AreEqual(typeof(InvalidOperationException), handle.ProcessingException.GetType());
			Assert.IsNull(handle.Response);
		}

		private string WriteFile(string name, string content)
		{
			string path = Path.Combine(tempDirectory, name);
			File.WriteAllText(path, content);
			return new Uri(path).AbsoluteUri;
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
	}
}
