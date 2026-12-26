using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests
{
	/// <summary>
	/// Every supported type written to JSON text and read back into a typed member must keep its exact value.
	/// </summary>
	public class JsonTypeRoundTripTest
	{
		public enum NumericEnum
		{
			Zero,
			One,
			Large = int.MaxValue
		}

		[JsonEnumString]
		public enum StringEnum
		{
			First,
			Second
		}

		[Flags]
		public enum FlagsEnum
		{
			None = 0,
			A = 1,
			B = 2,
			C = 4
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

		[TestCase(0.0)]
		[TestCase(0.1)]
		[TestCase(-0.1)]
		[TestCase(0.30000000000000004)]
		[TestCase(1.0 / 3.0)]
		[TestCase(123.456789)]
		[TestCase(1e22)]
		[TestCase(1e-300)]
		[TestCase(5e-324)]
		[TestCase(double.MaxValue)]
		[TestCase(double.MinValue)]
		public void DoublesRoundTrip(double value)
		{
			AssertRoundTrips(value);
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
		public void DecimalsRoundTrip()
		{
			AssertRoundTrips(decimal.MaxValue);
			AssertRoundTrips(decimal.MinValue);
			AssertRoundTrips(0.1m);
			AssertRoundTrips(1.10m);
			AssertRoundTrips(0.0000000000000000000000000001m);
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
		}

		[Test]
		public void EnumsRoundTrip()
		{
			AssertRoundTrips(NumericEnum.One);
			AssertRoundTrips(NumericEnum.Large);
			AssertRoundTrips(StringEnum.Second);
			AssertRoundTrips(FlagsEnum.A | FlagsEnum.C);
			AssertRoundTrips(FlagsEnum.None);
		}

		[Test]
		public void DateTimesRoundTrip()
		{
			AssertRoundTrips(new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Utc));
			AssertRoundTrips(new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Local));
			AssertRoundTrips(new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Unspecified));
			AssertRoundTrips(DateTime.MinValue);
			AssertRoundTrips(new DateTime(637500000000000001L, DateTimeKind.Utc));

			DateTime utc = RoundTrip(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), out _);
			Assert.AreEqual(DateTimeKind.Utc, utc.Kind);
		}

		[Test]
		public void DateTimesAreWrittenInIso8601()
		{
			string json = JsonProcessor.Serialize(new Holder<DateTime> { Value = new DateTime(2024, 2, 29, 13, 14, 15, 123, DateTimeKind.Utc) });
			Assert.AreEqual("{\"Value\":\"2024-02-29T13:14:15.1230000Z\"}", json);
		}

		[Test]
		public void DateTimesInTheOldFormatAreStillRead()
		{
			DateTime value = JsonProcessor.Deserialize<Holder<DateTime>>("{\"Value\":\"02\\/29\\/2024 13:14:15\"}").Value;
			Assert.AreEqual(new DateTime(2024, 2, 29, 13, 14, 15), value);
		}

		[TestCase("1.5", TestName = "FractionIntoIntegerThrows(1.5)")]
		[TestCase("-0.5", TestName = "FractionIntoIntegerThrows(-0.5)")]
		[TestCase("1e-1", TestName = "FractionIntoIntegerThrows(1e-1)")]
		public void FractionIntoIntegerThrows(string number)
		{
			Assert.Catch<Exception>(() => JsonProcessor.Deserialize<Holder<int>>("{\"Value\":" + number + "}"));
		}

		[TestCase("1.0", 1)]
		[TestCase("1e2", 100)]
		[TestCase("-2.000", -2)]
		public void WholeFloatingPointNumbersIntoIntegerAreRead(string number, int expected)
		{
			Assert.AreEqual(expected, JsonProcessor.Deserialize<Holder<int>>("{\"Value\":" + number + "}").Value);
		}

		[Test]
		public void OtherValueTypesRoundTrip()
		{
			AssertRoundTrips(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"));
			AssertRoundTrips(Guid.Empty);
			AssertRoundTrips(new Version(1, 2));
			AssertRoundTrips(new Version(1, 2, 3, 4));
		}

		[Test]
		public void UnityTypesRoundTrip()
		{
			AssertRoundTrips(new Vector2(0.1f, -1.0000001f));
			AssertRoundTrips(new Vector2Int(int.MinValue, int.MaxValue));
			AssertRoundTrips(new Vector3(16777215f, 0.1f, -3.4028235e38f));
			AssertRoundTrips(new Vector3Int(-1, 0, 1));
			AssertRoundTrips(new Vector4(0.1f, 0.2f, 0.3f, 1.401298e-45f));
			AssertRoundTrips(new Quaternion(0.1f, 0.2f, 0.3f, 0.9f));
			AssertRoundTrips(new Color(0.1f, 0.5f, 1f, 0.333f));
			AssertRoundTrips(new Color32(0, 128, 255, 1));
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

			JsonException exception = Assert.Throws<JsonException>(() => JsonProcessor.Serialize(node));

			// The failure is reported by the exception only, and not logged as well.
			LogAssert.NoUnexpectedReceived();

			// The original exception is kept, so that it shows where the failure came from.
			Assert.IsInstanceOf<SerializationException>(exception.InnerException);
			StringAssert.Contains("maximum depth", exception.InnerException.Message);
			Assert.IsNotNull(exception.InnerException.StackTrace);
			StringAssert.Contains(nameof(Node), exception.Message);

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
		public void SerializerDepthComesFromTheContext()
		{
			// The nodes are at depths 1 to 4, so a maximum depth of 3 stops at the last one.
			Node chain = new Node { Id = 0, Next = new Node { Id = 1, Next = new Node { Id = 2, Next = new Node { Id = 3 } } } };
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.Throws<SerializationException>(() => Serializer.Serialize(chain, new SerializationContext(definition, default, 3)));
			Assert.DoesNotThrow(() => Serializer.Serialize(chain, new SerializationContext(definition)));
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
