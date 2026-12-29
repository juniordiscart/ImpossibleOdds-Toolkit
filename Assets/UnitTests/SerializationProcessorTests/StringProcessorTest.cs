using System;
using System.Collections.Generic;
using System.Globalization;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The string processor only deserializes: it converts a value to a string when the target is a string, e.g. a number or a Guid.
	/// </summary>
	public class StringProcessorTest
	{
		private static TestSerializationDefinition Definition => new TestSerializationDefinition(new HashSet<Type>());

		[TestCase("")]
		[TestCase(" ")]
		[TestCase("alpha")]
		public void StringsAreKept(string value)
		{
			Assert.AreSame(value, new StringProcessor().DeserializeValue(Definition, typeof(string), value));
		}

		[TestCase("nl-BE")]
		[TestCase("de-DE")]
		public void ValuesAreConvertedWithTheInvariantCulture(string cultureName)
		{
			StringProcessor processor = new StringProcessor();
			CultureInfo previous = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

				Assert.AreEqual("123", processor.DeserializeValue(Definition, typeof(string), 123));
				Assert.AreEqual("1.5", processor.DeserializeValue(Definition, typeof(string), 1.5f));
				Assert.AreEqual("-0.25", processor.DeserializeValue(Definition, typeof(string), -0.25));
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		[Test]
		public void FormattableValuesAreConvertedWithTheInvariantCulture()
		{
			// Data built in code can hold these, e.g. a Guid for a string member. JSON and XML text never do.
			StringProcessor processor = new StringProcessor();
			CultureInfo previous = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-BE");

				Assert.AreEqual("0f8fad5b-d9cb-469f-a165-70867728950e", processor.DeserializeValue(Definition, typeof(string), Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e")));
				Assert.AreEqual("01:30:00.5000000", processor.DeserializeValue(Definition, typeof(string), new TimeSpan(0, 1, 30, 0, 500)));
				Assert.AreEqual(new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero).ToString(CultureInfo.InvariantCulture),
					processor.DeserializeValue(Definition, typeof(string), new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero)));
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		[Test]
		public void OtherDataAndTargetsAreNotAccepted()
		{
			StringProcessor processor = new StringProcessor();
			SerializationContext context = new SerializationContext(Definition);

			Assert.IsFalse(processor.TryDeserialize(typeof(string), null, context, out _), "Null is left to the null value processor.");
			Assert.IsFalse(processor.TryDeserialize(typeof(string), new object(), context, out _), "Only strings, convertible and formattable values are accepted, so that an object's type name is never used as its text.");
			Assert.IsFalse(processor.TryDeserialize(typeof(string), new List<int>(), context, out _));
			Assert.IsFalse(processor.TryDeserialize(typeof(int), "123", context, out _));
		}
	}
}
