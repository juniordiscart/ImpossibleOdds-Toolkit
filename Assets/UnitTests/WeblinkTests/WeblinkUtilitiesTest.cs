using System;
using ImpossibleOdds.Weblink;
using NUnit.Framework;

namespace Tests.Weblink
{
	public class WeblinkUtilitiesTest
	{
		private class Target
		{
			[TestResponseCallback(typeof(TestResponse))]
			private void OnResponse()
			{ }
		}

		[Test]
		public void ResponseTypeIsResolvedPerAttributeType()
		{
			// Query the other attribute first, so a cache shared between attribute types would return the wrong result.
			Assert.AreEqual(typeof(OtherResponse), WeblinkUtilities.GetResponseType<OtherResponseTypeAttribute>(typeof(DualTestRequest)));
			Assert.AreEqual(typeof(TestResponse), WeblinkUtilities.GetResponseType<TestResponseTypeAttribute>(typeof(DualTestRequest)));
		}

		[Test]
		public void MissingAttributeIsNotMaskedByAnotherAttributeType()
		{
			Assert.IsTrue(WeblinkUtilities.IsResponseTypeDefined<OtherResponseTypeAttribute>(typeof(OtherOnlyTestRequest)));
			Assert.IsFalse(WeblinkUtilities.IsResponseTypeDefined<TestResponseTypeAttribute>(typeof(OtherOnlyTestRequest)));
		}

		[Test]
		public void ResponseTypeIsInheritedFromBaseRequest()
		{
			Assert.AreEqual(typeof(TestResponse), WeblinkUtilities.GetResponseType<TestResponseTypeAttribute>(typeof(InheritingTestRequest)));
		}

		[Test]
		public void ResponseTypeOnDerivedRequestTakesPrecedence()
		{
			Assert.AreEqual(typeof(DerivedTestResponse), WeblinkUtilities.GetResponseType<TestResponseTypeAttribute>(typeof(OverridingTestRequest)));
		}

		[Test]
		public void InvokeResponseCallbackRejectsHandleWithoutRequest()
		{
			Assert.Throws<ArgumentNullException>(() =>
				WeblinkUtilities.InvokeResponseCallback<TestResponseCallbackAttribute, TestResponseTypeAttribute>(new Target(), new TestMessageHandle(null)));
		}
	}
}
