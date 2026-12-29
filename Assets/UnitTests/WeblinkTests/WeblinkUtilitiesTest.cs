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

		[TestCase(typeof(TestRequest), typeof(TestResponse))]
		[TestCase(typeof(InheritingTestRequest), typeof(TestResponse))]
		[TestCase(typeof(OverridingTestRequest), typeof(DerivedTestResponse))]
		[TestCase(typeof(UntypedTestRequest), null)]
		public void ResponseTypeIsResolvedFromTheRequestType(Type requestType, Type expectedResponseType)
		{
			Assert.AreEqual(expectedResponseType, WeblinkUtilities.GetResponseType<TestResponseTypeAttribute>(requestType));
			Assert.AreEqual(expectedResponseType != null, WeblinkUtilities.IsResponseTypeDefined<TestResponseTypeAttribute>(requestType));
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

		[TestCase(typeof(string))]
		[TestCase(typeof(IWeblinkResponse))]
		[TestCase(typeof(AbstractTestResponse))]
		public void ResponseTypeAttributeRejectsTypesThatCannotBeInstantiatedAsResponse(Type responseType)
		{
			Assert.Throws<WeblinkException>(() => new TestResponseTypeAttribute(responseType));
		}

		[Test]
		public void InvokeResponseCallbackRejectsHandleWithoutRequest()
		{
			Assert.Throws<ArgumentNullException>(() =>
				WeblinkUtilities.InvokeResponseCallback<TestResponseCallbackAttribute, TestResponseTypeAttribute>(new Target(), new TestMessageHandle(null)));
		}
	}
}
