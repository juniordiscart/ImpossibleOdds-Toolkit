using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using ImpossibleOdds.Http;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Weblink
{
	/// <summary>
	/// Tests the value types the HTTP header and URL definitions support: values that can be written as text.
	/// Values of other types must fail, rather than be written as the name of a collection type.
	/// </summary>
	public class HttpParameterSerializationTest
	{
		[HttpEnumString]
		public enum Platform
		{
			[HttpEnumAlias("pc")]
			Desktop,
			Mobile
		}

		[HttpHeaderObject]
		public class Headers
		{
			[HttpHeaderField("int")]
			public int Int;
			[HttpHeaderField("bool")]
			public bool Bool;
			[HttpHeaderField("string")]
			public string String;
			[HttpHeaderField("decimal")]
			public decimal Decimal;
			[HttpHeaderField("enum")]
			public Platform Enum;
			[HttpHeaderField("dateTime")]
			public DateTime DateTime;
			[HttpHeaderField("timeSpan")]
			public TimeSpan TimeSpan;
			[HttpHeaderField("version")]
			public Version Version;
			[HttpHeaderField("guid")]
			public Guid Guid;
			[HttpHeaderField("address")]
			public IPAddress Address;
			[HttpHeaderField("endPoint")]
			public IPEndPoint EndPoint;
		}

		[HttpUrlObject]
		public class Parameters
		{
			[HttpUrlField("int")]
			public int Int;
			[HttpUrlField("bool")]
			public bool Bool;
			[HttpUrlField("string")]
			public string String;
			[HttpUrlField("decimal")]
			public decimal Decimal;
			[HttpUrlField("enum")]
			public Platform Enum;
			[HttpUrlField("dateTime")]
			public DateTime DateTime;
			[HttpUrlField("timeSpan")]
			public TimeSpan TimeSpan;
			[HttpUrlField("version")]
			public Version Version;
			[HttpUrlField("guid")]
			public Guid Guid;
			[HttpUrlField("address")]
			public IPAddress Address;
			[HttpUrlField("endPoint")]
			public IPEndPoint EndPoint;
		}

		public class Unsupported
		{
			public int value = 1;
		}

		[HttpHeaderObject]
		public class VectorHeader
		{
			[HttpHeaderField("value")]
			public Vector2 Value = new Vector2(1f, 2f);
		}

		[HttpHeaderObject]
		public class ListHeader
		{
			[HttpHeaderField("value")]
			public List<int> Value = new List<int> { 1, 2 };
		}

		[HttpHeaderObject]
		public class ObjectHeader
		{
			[HttpHeaderField("value")]
			public Unsupported Value = new Unsupported();
		}

		[HttpUrlObject]
		public class VectorParameter
		{
			[HttpUrlField("value")]
			public Vector2 Value = new Vector2(1f, 2f);
		}

		[HttpUrlObject]
		public class ListParameter
		{
			[HttpUrlField("value")]
			public List<int> Value = new List<int> { 1, 2 };
		}

		[HttpUrlObject]
		public class ObjectParameter
		{
			[HttpUrlField("value")]
			public Unsupported Value = new Unsupported();
		}

		[HttpBodyObject]
		public class Body
		{
			[HttpBodyField("amount")]
			public decimal Amount;
		}

		private static readonly decimal Amount = 79228162514264337593543950.335m;

		/// <summary>
		/// A value of each documented type, by the name of the member holding it in the header and URL holders.
		/// </summary>
		private static readonly Dictionary<string, object> SampleValues = new Dictionary<string, object>
		{
			{ "Int", -5 },
			{ "Bool", true },
			{ "String", "text" },
			{ "Decimal", Amount },
			{ "Enum", Platform.Desktop },
			{ "DateTime", new DateTime(2024, 2, 29, 13, 45, 30, DateTimeKind.Utc) },
			{ "TimeSpan", new TimeSpan(1, 2, 3, 4) },
			{ "Version", new Version(1, 2, 3) },
			{ "Guid", new Guid("6f9619ff-8b86-d011-b42d-00c04fc964ff") },
			{ "Address", IPAddress.Parse("192.168.1.20") },
			{ "EndPoint", new IPEndPoint(IPAddress.Parse("10.0.0.1"), 8080) }
		};

		private static object CreateFilledHolder(Type holderType)
		{
			object holder = Activator.CreateInstance(holderType);
			foreach (KeyValuePair<string, object> sample in SampleValues)
			{
				holderType.GetField(sample.Key).SetValue(holder, sample.Value);
			}

			return holder;
		}

		private static SerializationContext CreateContext(Type definitionType)
		{
			return new SerializationContext((ISerializationDefinition)Activator.CreateInstance(definitionType));
		}

		private static IEnumerable<TestCaseData> TextValueCases()
		{
			yield return new TestCaseData(typeof(HttpHeaderSerializationDefinition), typeof(Headers));
			yield return new TestCaseData(typeof(HttpUrlSerializationDefinition), typeof(Parameters));
		}

		private static IEnumerable<TestCaseData> UnsupportedValueCases()
		{
			yield return new TestCaseData(typeof(HttpHeaderSerializationDefinition), typeof(VectorHeader));
			yield return new TestCaseData(typeof(HttpHeaderSerializationDefinition), typeof(ListHeader));
			yield return new TestCaseData(typeof(HttpHeaderSerializationDefinition), typeof(ObjectHeader));
			yield return new TestCaseData(typeof(HttpUrlSerializationDefinition), typeof(VectorParameter));
			yield return new TestCaseData(typeof(HttpUrlSerializationDefinition), typeof(ListParameter));
			yield return new TestCaseData(typeof(HttpUrlSerializationDefinition), typeof(ObjectParameter));
		}

		[TestCaseSource(nameof(TextValueCases))]
		public void SupportedValuesAreWrittenAsText(Type definitionType, Type holderType)
		{
			IDictionary data = (IDictionary)Serializer.Serialize(CreateFilledHolder(holderType), CreateContext(definitionType));

			Assert.AreEqual(11, data.Count);
			foreach (DictionaryEntry entry in data)
			{
				Assert.IsInstanceOf<string>(entry.Value, $"The value of {entry.Key} should be written as text.");
			}

			Assert.AreEqual("-5", data["int"]);
			Assert.AreEqual("True", data["bool"]);
			Assert.AreEqual("79228162514264337593543950.335", data["decimal"]);
			Assert.AreEqual("pc", data["enum"], "The HTTP enum attributes apply.");
			Assert.AreEqual("192.168.1.20", data["address"]);
			Assert.AreEqual("10.0.0.1:8080", data["endPoint"]);
		}

		[TestCaseSource(nameof(TextValueCases))]
		public void SupportedValuesRoundTrip(Type definitionType, Type holderType)
		{
			SerializationContext context = CreateContext(definitionType);
			object source = CreateFilledHolder(holderType);

			object result = Serializer.Deserialize(holderType, Serializer.Serialize(source, context), context);

			foreach (KeyValuePair<string, object> sample in SampleValues)
			{
				Assert.AreEqual(sample.Value, holderType.GetField(sample.Key).GetValue(result), sample.Key);
			}
		}

		[TestCaseSource(nameof(UnsupportedValueCases))]
		public void UnsupportedValueThrows(Type definitionType, Type holderType)
		{
			object holder = Activator.CreateInstance(holderType);
			SerializationContext context = CreateContext(definitionType);
			Assert.Throws<SerializationException>(() => Serializer.Serialize(holder, context));
		}

		[Test]
		public void BodyRoundTripsDecimal()
		{
			SerializationContext context = new SerializationContext(new HttpBodySerializationDefinition());
			object data = Serializer.Serialize(new Body { Amount = Amount }, context);

			Body result = (Body)Serializer.Deserialize(typeof(Body), data, context);

			Assert.AreEqual(Amount, result.Amount, "The full precision of the decimal is kept.");
		}
	}
}
