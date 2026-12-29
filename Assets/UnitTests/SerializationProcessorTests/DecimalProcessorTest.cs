using System;
using System.Collections.Generic;
using System.Globalization;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// A decimal is passed through when the definition supports it, and written as a culture-invariant string otherwise.
	/// </summary>
	public class DecimalProcessorTest
	{
		private static TestSerializationDefinition StringDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });

		[Test]
		public void SupportedDecimalIsPassedThrough()
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(decimal), typeof(string) });

			Assert.AreEqual(123.12345m, new DecimalProcessor().SerializeValue(definition, 123.12345m));
		}

		[Test]
		public void DecimalIsWrittenAsAStringWhenNotSupported()
		{
			Assert.AreEqual("123.12345", new DecimalProcessor().SerializeValue(StringDefinition, 123.12345m));
		}

		[Test]
		public void DecimalIsNotSerializedWithoutDecimalOrStringSupport()
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(double) });

			Assert.IsFalse(new DecimalProcessor().TrySerialize(1.5m, new SerializationContext(definition), out _));
		}

		[TestCase("nl-BE")]
		[TestCase("de-DE")]
		public void StringsDontDependOnTheCurrentCulture(string cultureName)
		{
			// The value is written with the invariant culture, and must be read with it as well, whatever the current culture.
			DecimalProcessor processor = new DecimalProcessor();
			CultureInfo previous = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

				object serialized = processor.SerializeValue(StringDefinition, 1.5m);
				Assert.AreEqual("1.5", serialized);
				Assert.AreEqual(1.5m, processor.DeserializeValue(StringDefinition, typeof(decimal), serialized));
				Assert.AreEqual(1234.5m, processor.DeserializeValue(StringDefinition, typeof(decimal), "1234.5"));
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		private static IEnumerable<TestCaseData> ReadableValues()
		{
			yield return new TestCaseData(123.12345m, 123.12345m).SetName("DecimalIsRead(decimal)");
			yield return new TestCaseData("-7.25", -7.25m).SetName("DecimalIsRead(string)");
			yield return new TestCaseData(101, 101m).SetName("DecimalIsRead(int)");
			yield return new TestCaseData(101L, 101m).SetName("DecimalIsRead(long)");
			yield return new TestCaseData(0.5, 0.5m).SetName("DecimalIsRead(double)");
		}

		[TestCaseSource(nameof(ReadableValues))]
		public void DecimalIsRead(object data, decimal expected)
		{
			Assert.AreEqual(expected, new DecimalProcessor().DeserializeValue(StringDefinition, typeof(decimal), data));
		}

		[TestCase("not a number")]
		[TestCase("")]
		[TestCase("100.1.1")]
		public void InvalidStringThrows(string data)
		{
			Assert.Throws<SerializationException>(() => new DecimalProcessor().DeserializeValue(StringDefinition, typeof(decimal), data));
		}

		[Test]
		public void NumberTooLargeForADecimalThrows()
		{
			Assert.Throws<SerializationException>(() => new DecimalProcessor().DeserializeValue(StringDefinition, typeof(decimal), 1e30));
		}
	}
}
