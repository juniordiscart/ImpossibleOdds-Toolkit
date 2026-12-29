using System;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	public class TimeSpanProcessorTest
	{
		private static TestSerializationDefinition StringDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });
		private static TestSerializationDefinition LongDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(long) });

		private static IEnumerable<TestCaseData> Values()
		{
			yield return new TestCaseData(TimeSpan.Zero).SetName("Zero");
			yield return new TestCaseData(TimeSpan.FromTicks(1)).SetName("OneTick");
			yield return new TestCaseData(new TimeSpan(1, 2, 3, 4, 567)).SetName("DaysAndMilliseconds");
			yield return new TestCaseData(new TimeSpan(-3, -4, -5)).SetName("Negative");
			yield return new TestCaseData(TimeSpan.MinValue).SetName("MinValue");
			yield return new TestCaseData(TimeSpan.MaxValue).SetName("MaxValue");
		}

		[TestCaseSource(nameof(Values))]
		public void RoundTripsAsString(TimeSpan value)
		{
			TimeSpanProcessor processor = new TimeSpanProcessor();

			object serialized = processor.SerializeValue(StringDefinition, value);
			Assert.AreEqual(value.ToString("c"), serialized);
			Assert.AreEqual(value, processor.DeserializeValue(StringDefinition, typeof(TimeSpan), serialized));
		}

		[TestCaseSource(nameof(Values))]
		public void RoundTripsAsTicks(TimeSpan value)
		{
			TimeSpanProcessor processor = new TimeSpanProcessor();

			object serialized = processor.SerializeValue(LongDefinition, value);
			Assert.AreEqual(value.Ticks, serialized);
			Assert.AreEqual(value, processor.DeserializeValue(LongDefinition, typeof(TimeSpan), serialized));
		}

		[Test]
		public void TicksAreWrittenWhenStringsAreNotPreferred()
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(string), typeof(long) });
			TimeSpanProcessor processor = new TimeSpanProcessor() { PreferStringSerialization = false };
			TimeSpan value = TimeSpan.FromSeconds(90);

			Assert.AreEqual(value.Ticks, processor.SerializeValue(definition, value));
			Assert.IsFalse(processor.CanSerialize(value, StringDefinition));
		}

		[Test]
		public void SupportedTypeIsPassedThrough()
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(TimeSpan), typeof(string) });
			TimeSpan value = TimeSpan.FromHours(5);

			Assert.AreEqual(value, new TimeSpanProcessor().SerializeValue(definition, value));
			Assert.AreEqual(value, new TimeSpanProcessor().DeserializeValue(definition, typeof(TimeSpan), value));
		}

		[Test]
		public void FormatIsWrittenAndReadExactly()
		{
			TimeSpanProcessor processor = new TimeSpanProcessor() { Format = @"mm\:ss" };
			TimeSpan value = new TimeSpan(0, 12, 34);

			object serialized = processor.SerializeValue(StringDefinition, value);
			Assert.AreEqual("12:34", serialized);

			// Without the format, "12:34" would be read as 12 hours and 34 minutes.
			Assert.AreEqual(value, processor.DeserializeValue(StringDefinition, typeof(TimeSpan), serialized));
		}

		[Test]
		public void ValueNotMatchingFormatFallsBackToGeneralParsing()
		{
			TimeSpanProcessor processor = new TimeSpanProcessor() { Format = @"mm\:ss" };
			Assert.AreEqual(new TimeSpan(1, 2, 3, 4), processor.DeserializeValue(StringDefinition, typeof(TimeSpan), "1.02:03:04"));
		}

		[TestCase("")]
		[TestCase(" ")]
		[TestCase("not a time span")]
		[TestCase("1:60:00")]
		public void InvalidStringThrows(string value)
		{
			Assert.Throws<SerializationException>(() => new TimeSpanProcessor().DeserializeValue(StringDefinition, typeof(TimeSpan), value));
		}

		[Test]
		public void OtherValuesAreNotAccepted()
		{
			TestSerializationDefinition definition = StringDefinition;
			TimeSpanProcessor processor = new TimeSpanProcessor();

			Assert.IsFalse(processor.CanSerialize("00:01:00", definition));
			Assert.IsFalse(processor.CanSerialize(null, definition));
			Assert.IsFalse(processor.CanSerialize(DateTime.Now, definition));
			Assert.IsFalse(processor.CanSerialize(TimeSpan.Zero, new TestSerializationDefinition(new HashSet<Type>())));
			Assert.IsFalse(processor.CanDeserialize(typeof(string), "00:01:00", definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(TimeSpan), null, definition));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(null, "00:01:00", definition));
		}

		[TestCase(true)]
		[TestCase('A')]
		[TestCase(1.5)]
		[TestCase(1e30)]
		[TestCase(ulong.MaxValue)]
		public void ValuesThatArentWholeNumbersOfTicksThrow(object value)
		{
			Assert.Throws<SerializationException>(() => new TimeSpanProcessor().DeserializeValue(LongDefinition, typeof(TimeSpan), value));
		}

		[Test]
		public void WholeFloatingPointNumbersAreRead()
		{
			Assert.AreEqual(TimeSpan.FromTicks(1000), new TimeSpanProcessor().DeserializeValue(LongDefinition, typeof(TimeSpan), 1000.0));
		}
	}
}
