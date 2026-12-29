using System.Collections.Generic;
using ImpossibleOdds.Http;
using NUnit.Framework;

namespace Tests.Weblink
{
	public class UrlUtilitiesTest
	{
		[Test]
		public void WhitespaceValueIsEscapedInsteadOfThrowing()
		{
			string url = null;
			Assert.DoesNotThrow(() => url = UrlUtilities.BuildUrlQuery("http://host/path", new Dictionary<string, string> { { "q", " " } }));

			StringAssert.DoesNotContain(" ", url);
			Assert.AreEqual(" ", UrlUtilities.ExtractUrlQueryParameters(url)["q"]);
		}

		[Test]
		public void EmptyValueIsWrittenAndNullIsLeftOut()
		{
			// Like headers, only a null value is left out. An empty value tells the server it's empty.
			Assert.AreEqual("http://host/path?q=", UrlUtilities.BuildUrlQuery("http://host/path", new Dictionary<string, string> { { "q", string.Empty } }));
			Assert.AreEqual("http://host/path", UrlUtilities.BuildUrlQuery("http://host/path", new Dictionary<string, string> { { "q", null } }));
		}

		[Test]
		public void QueryIsInsertedBeforeFragment()
		{
			Assert.AreEqual("http://host/path?q=1#frag", UrlUtilities.BuildUrlQuery("http://host/path#frag", new Dictionary<string, string> { { "q", "1" } }));
			Assert.AreEqual("http://host/path?a=1&q=1#frag", UrlUtilities.BuildUrlQuery("http://host/path?a=1#frag", new Dictionary<string, string> { { "q", "1" } }));
			Assert.AreEqual("http://host/path?q=1", UrlUtilities.AppendUrlParam("http://host/path?", "q=1"));
		}

		[Test]
		public void ExtractIgnoresFragmentAndUnescapes()
		{
			Dictionary<string, string> parameters = UrlUtilities.ExtractUrlQueryParameters("http://host/path?a=b%26c&d%20e=1#frag");

			Assert.AreEqual(2, parameters.Count);
			Assert.AreEqual("b&c", parameters["a"]);
			Assert.AreEqual("1", parameters["d e"]);
		}

		[Test]
		public void ExtractRoundTripsBuiltQuery()
		{
			Dictionary<string, string> source = new Dictionary<string, string> { { "key&=", "value with spaces/?&=" } };
			string url = UrlUtilities.BuildUrlQuery("http://host/path", source);

			CollectionAssert.AreEquivalent(source, UrlUtilities.ExtractUrlQueryParameters(url));
		}
	}
}
