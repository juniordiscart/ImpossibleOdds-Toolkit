using System;
using System.Collections.Generic;
using System.Net;
using System.Reflection;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests
{
	/// <summary>
	/// Every supported type written to JSON text and read back into a typed member must keep its exact value.
	/// The processors behind these types are tested on their own in the SerializationProcessorTests; these tests cover
	/// the JSON definition supporting them, and the JSON text they are written as.
	/// </summary>
	public class JsonTypeRoundTripTest
	{
		[JsonEnumString]
		public enum StringEnum
		{
			First,
			Second
		}

		[JsonObject]
		public class Holder<T>
		{
			[JsonField]
			public T Value;
		}

		[JsonObject]
		public class Node
		{
			[JsonField]
			public int Id;

			[JsonField]
			public Node Next;
		}

		private static T RoundTrip<T>(T value, out string json)
		{
			json = JsonProcessor.Serialize(new Holder<T> { Value = value });
			return JsonProcessor.Deserialize<Holder<T>>(json).Value;
		}

		private static void AssertRoundTrips<T>(T value)
		{
			T result = RoundTrip(value, out string json);
			Assert.AreEqual(value, result, $"Written as {json}.");
		}

		private static IEnumerable<TestCaseData> IntegerCases()
		{
			yield return new TestCaseData((object)sbyte.MinValue).SetName("sbyte.MinValue");
			yield return new TestCaseData((object)sbyte.MaxValue).SetName("sbyte.MaxValue");
			yield return new TestCaseData((object)byte.MaxValue).SetName("byte.MaxValue");
			yield return new TestCaseData((object)short.MinValue).SetName("short.MinValue");
			yield return new TestCaseData((object)ushort.MaxValue).SetName("ushort.MaxValue");
			yield return new TestCaseData((object)int.MinValue).SetName("int.MinValue");
			yield return new TestCaseData((object)int.MaxValue).SetName("int.MaxValue");
			yield return new TestCaseData((object)uint.MaxValue).SetName("uint.MaxValue");
			yield return new TestCaseData((object)long.MinValue).SetName("long.MinValue");
			yield return new TestCaseData((object)long.MaxValue).SetName("long.MaxValue");
			yield return new TestCaseData((object)9223372036854775808UL).SetName("ulong 2^63");
			yield return new TestCaseData((object)ulong.MaxValue).SetName("ulong.MaxValue");
		}

		[TestCaseSource(nameof(IntegerCases))]
		public void IntegersRoundTrip(object value)
		{
			switch (value)
			{
				case sbyte v:
					AssertRoundTrips(v);
					break;
				case byte v:
					AssertRoundTrips(v);
					break;
				case short v:
					AssertRoundTrips(v);
					break;
				case ushort v:
					AssertRoundTrips(v);
					break;
				case int v:
					AssertRoundTrips(v);
					break;
				case uint v:
					AssertRoundTrips(v);
					break;
				case long v:
					AssertRoundTrips(v);
					break;
				case ulong v:
					AssertRoundTrips(v);
					break;
				default:
					Assert.Fail($"Unhandled type {value.GetType().Name}.");
					break;
			}
		}

		[TestCase(0f)]
		[TestCase(0.1f)]
		[TestCase(1.1f)]
		[TestCase(-123.456f)]
		[TestCase(16777215f)]
		[TestCase(1.0000001f)]
		[TestCase(3.4028235e38f)]
		[TestCase(-3.4028235e38f)]
		[TestCase(1.401298e-45f)]
		public void FloatsRoundTrip(float value)
		{
			AssertRoundTrips(value);
		}

		[Test]
		public void TextRoundTrips()
		{
			AssertRoundTrips('A');
			AssertRoundTrips('"');
			AssertRoundTrips('\\');
			AssertRoundTrips('\0');
			AssertRoundTrips('\u001F');
			AssertRoundTrips('\u00E9');
			AssertRoundTrips(string.Empty);
			AssertRoundTrips("a\"b\\c/d\b\f\n\r\t\u0000\u000B\u001F");
			AssertRoundTrips("caf\u00E9 \u65E5\u672C \U0001F600 \u2028");
			AssertRoundTrips("ends with \\");
			AssertRoundTrips("[{\"not\": \"json\"}]");
			AssertRoundTrips<string>(null);
		}

		[Test]
		public void BooleansAndNullablesRoundTrip()
		{
			AssertRoundTrips(true);
			AssertRoundTrips(false);
			AssertRoundTrips<int?>(null);
			AssertRoundTrips<int?>(5);
			AssertRoundTrips<double?>(0.1);
			AssertRoundTrips<bool?>(false);

			List<float?> nullableEntries = new List<float?> { 1.5f, null, -2f };
			CollectionAssert.AreEqual(nullableEntries, RoundTrip(nullableEntries, out _));
		}

		[Test]
		public void DateTimesRoundTripWithTheirKind()
		{
			DateTime[] values =
			{
				new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Utc),
				new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Local),
				new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Unspecified),
				DateTime.MinValue,
				new DateTime(637500000000000001L, DateTimeKind.Utc)
			};

			foreach (DateTime value in values)
			{
				DateTime result = RoundTrip(value, out string json);

				// DateTime equality ignores the kind, so it's checked separately.
				Assert.AreEqual(value, result, $"Written as {json}.");
				Assert.AreEqual(value.Kind, result.Kind, $"Written as {json}.");
			}
		}

		private static IEnumerable<TestCaseData> DocumentedDataTypes()
		{
			yield return new TestCaseData(typeof(ulong), ulong.MaxValue, "18446744073709551615").SetName("DataTypeIsWrittenAsDocumented(ulong as a number)");
			yield return new TestCaseData(typeof(float), 0.1f, "0.1").SetName("DataTypeIsWrittenAsDocumented(float as a number)");
			yield return new TestCaseData(typeof(char), 'A', "\"A\"").SetName("DataTypeIsWrittenAsDocumented(char as a string)");
			yield return new TestCaseData(typeof(decimal), 0.1m, "\"0.1\"").SetName("DataTypeIsWrittenAsDocumented(decimal as a string)");
			yield return new TestCaseData(typeof(decimal), decimal.MinValue, "\"-79228162514264337593543950335\"").SetName("DataTypeIsWrittenAsDocumented(decimal with all of its digits)");
			yield return new TestCaseData(typeof(Guid), Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"), "\"0f8fad5b-d9cb-469f-a165-70867728950e\"").SetName("DataTypeIsWrittenAsDocumented(Guid as a string)");
			yield return new TestCaseData(typeof(Version), new Version(1, 2, 3, 4), "\"1.2.3.4\"").SetName("DataTypeIsWrittenAsDocumented(Version in full)");
			yield return new TestCaseData(typeof(DateTime), new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Utc), "\"2024-02-29T13:14:15.1230000Z\"").SetName("DataTypeIsWrittenAsDocumented(DateTime in ISO 8601)");
			yield return new TestCaseData(typeof(TimeSpan), new TimeSpan(1, 2, 3, 4, 500), "\"1.02:03:04.5000000\"").SetName("DataTypeIsWrittenAsDocumented(TimeSpan in the constant format)");
			yield return new TestCaseData(typeof(IPAddress), IPAddress.Parse("192.168.0.1"), "\"192.168.0.1\"").SetName("DataTypeIsWrittenAsDocumented(IPv4 address)");
			yield return new TestCaseData(typeof(IPAddress), IPAddress.Parse("::1"), "\"::1\"").SetName("DataTypeIsWrittenAsDocumented(IPv6 address)");
			yield return new TestCaseData(typeof(IPEndPoint), new IPEndPoint(IPAddress.Parse("192.168.0.1"), 8080), "\"192.168.0.1:8080\"").SetName("DataTypeIsWrittenAsDocumented(IPv4 end point)");
			yield return new TestCaseData(typeof(IPEndPoint), new IPEndPoint(IPAddress.Parse("::1"), 8080), "\"[::1]:8080\"").SetName("DataTypeIsWrittenAsDocumented(IPv6 end point)");
			yield return new TestCaseData(typeof(int?), 5, "5").SetName("DataTypeIsWrittenAsDocumented(nullable with a value)");
			yield return new TestCaseData(typeof(int?), null, "null").SetName("DataTypeIsWrittenAsDocumented(nullable without a value)");
			yield return new TestCaseData(typeof(Vector3), new Vector3(1f, 2f, 3f), "{\"x\":1,\"y\":2,\"z\":3}").SetName("DataTypeIsWrittenAsDocumented(Unity type as an object)");
		}

		/// <summary>
		/// The JSON text of the types in the Data Types section of the JSON documentation, which also reads back to the same value.
		/// </summary>
		[TestCaseSource(nameof(DocumentedDataTypes))]
		public void DataTypeIsWrittenAsDocumented(Type valueType, object value, string expectedJson)
		{
			Type holderType = typeof(Holder<>).MakeGenericType(valueType);
			FieldInfo valueField = holderType.GetField(nameof(Holder<int>.Value));
			object holder = Activator.CreateInstance(holderType);
			valueField.SetValue(holder, value);

			string json = JsonProcessor.Serialize(holder);
			Assert.AreEqual($"{{\"Value\":{expectedJson}}}", json);
			Assert.AreEqual(value, valueField.GetValue(JsonProcessor.Deserialize(holderType, json)));
		}

		[Test]
		public void DateTimesInTheOldFormatAreStillRead()
		{
			DateTime value = JsonProcessor.Deserialize<Holder<DateTime>>("{\"Value\":\"02\\/29\\/2024 13:14:15\"}").Value;
			Assert.AreEqual(new DateTime(2024, 2, 29, 13, 14, 15), value);
		}

		[Test]
		public void TimeSpansAreReadFromTicks()
		{
			TimeSpan value = JsonProcessor.Deserialize<Holder<TimeSpan>>("{\"Value\":600000000}").Value;
			Assert.AreEqual(TimeSpan.FromMinutes(1), value);
		}

		[Test]
		public void CollectionsRoundTrip()
		{
			int[] array = { 1, -2, 3 };
			CollectionAssert.AreEqual(array, RoundTrip(array, out _));

			List<double> list = new List<double> { 0.1, 1.0 / 3.0, double.MaxValue };
			CollectionAssert.AreEqual(list, RoundTrip(list, out _));

			List<string> strings = new List<string> { "a", null, string.Empty, "\"" };
			CollectionAssert.AreEqual(strings, RoundTrip(strings, out _));

			List<List<int>> nested = new List<List<int>> { new List<int>(), new List<int> { 1 }, new List<int> { 2, 3 } };
			List<List<int>> nestedResult = RoundTrip(nested, out _);
			Assert.AreEqual(nested.Count, nestedResult.Count);
			for (int i = 0; i < nested.Count; ++i)
			{
				CollectionAssert.AreEqual(nested[i], nestedResult[i]);
			}

			Dictionary<string, double> lookup = new Dictionary<string, double> { { "a", 0.1 }, { "", -1 }, { "with \"quote\"", 2.5 } };
			CollectionAssert.AreEquivalent(lookup, RoundTrip(lookup, out _));

			Dictionary<int, string> intKeys = new Dictionary<int, string> { { -1, "a" }, { 0, null }, { int.MaxValue, "b" } };
			CollectionAssert.AreEquivalent(intKeys, RoundTrip(intKeys, out _));

			Dictionary<StringEnum, int> enumKeys = new Dictionary<StringEnum, int> { { StringEnum.First, 1 }, { StringEnum.Second, 2 } };
			CollectionAssert.AreEquivalent(enumKeys, RoundTrip(enumKeys, out _));
		}

		[Test]
		public void CyclicObjectGraphThrowsWithoutCrashing()
		{
			Node node = new Node { Id = 1 };
			node.Next = node;

			// A cycle is a problem of the object graph rather than of JSON, so the serializer's own exception passes through.
			SerializationException exception = Assert.Throws<SerializationException>(() => JsonProcessor.Serialize(node));

			// The failure is reported by the exception only, and not logged as well.
			LogAssert.NoUnexpectedReceived();

			StringAssert.Contains("maximum depth", exception.Message);

			// The nesting depth is restored after the failure.
			Assert.AreEqual("{\"Id\":2,\"Next\":null}", JsonProcessor.Serialize(new Node { Id = 2 }));
		}

		[Test]
		public void DeeplyNestedObjectsRoundTrip()
		{
			// Within the limits of both the JSON text and the serializer.
			Node root = new Node { Id = 0 };
			Node current = root;
			for (int i = 1; i < 100; ++i)
			{
				current.Next = new Node { Id = i };
				current = current.Next;
			}

			Node result = RoundTrip(root, out _);
			for (int i = 0; i < 100; ++i)
			{
				Assert.AreEqual(i, result.Id);
				result = result.Next;
			}

			Assert.IsNull(result);
		}

		[Test]
		public void TopLevelValuesRoundTrip()
		{
			Assert.AreEqual(0.1, JsonProcessor.Deserialize<double>(JsonProcessor.Serialize(0.1)));
			Assert.AreEqual(ulong.MaxValue, JsonProcessor.Deserialize<ulong>(JsonProcessor.Serialize(ulong.MaxValue)));
			Assert.AreEqual("x\"y", JsonProcessor.Deserialize<string>(JsonProcessor.Serialize("x\"y")));
			CollectionAssert.AreEqual(new[] { 1.5f, 2.5f }, JsonProcessor.Deserialize<float[]>(JsonProcessor.Serialize(new[] { 1.5f, 2.5f })));
		}
	}
}
