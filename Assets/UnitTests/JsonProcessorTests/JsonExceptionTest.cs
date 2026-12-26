using System;
using ImpossibleOdds.Json;
using NUnit.Framework;

namespace Tests
{
	public class JsonExceptionTest
	{
		[Test]
		public void KeepsTheInnerException()
		{
			InvalidOperationException inner = new InvalidOperationException("inner");
			JsonException exception = new JsonException("outer", inner);

			Assert.AreEqual("outer", exception.Message);
			Assert.AreSame(inner, exception.InnerException);
		}
	}
}
