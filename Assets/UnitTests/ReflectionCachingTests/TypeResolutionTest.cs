using System;
using System.Diagnostics;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class TypeResolutionTest
	{
		[JsonType(typeof(TrMovie)),
		 JsonType(typeof(TrSeries), Value = "series"),
		 XmlType(typeof(TrMovie)),
		 XmlType(typeof(TrSeries), Value = "series", KeyOverride = "Kind", SetAsElement = true)]
		[JsonObject, XmlObject]
		public class TrProduction
		{
			[JsonField, XmlElement]
			public string title;
		}

		[JsonObject, XmlObject]
		public class TrMovie : TrProduction
		{
			[JsonField, XmlElement]
			public int length;
		}

		// The mini-series type is only declared on its direct parent, not on the root of the hierarchy.
		[JsonType(typeof(TrMiniSeries), Value = "mini"),
		 XmlType(typeof(TrMiniSeries), Value = "mini", KeyOverride = "Kind", SetAsElement = true)]
		[JsonObject, XmlObject]
		public class TrSeries : TrProduction
		{
			[JsonField, XmlElement]
			public int seasons;
		}

		[JsonObject, XmlObject]
		public class TrMiniSeries : TrSeries
		{ }

		[JsonType(typeof(TrShapeImpl)), XmlType(typeof(TrShapeImpl))]
		public interface ITrShape
		{ }

		[JsonObject, XmlObject]
		public class TrShapeImpl : ITrShape
		{
			[JsonField, XmlElement]
			public int corners;
		}

		[JsonObject, XmlObject]
		public class TrVehicle
		{ }

		// Declared on the sub-type itself, pointing back to its base type.
		[JsonType(typeof(TrVehicle), Value = "car"),
		 XmlType(typeof(TrVehicle), Value = "car")]
		[JsonObject, XmlObject]
		public class TrCar : TrVehicle
		{
			[JsonField, XmlElement]
			public int wheels;
		}

		private static Type[] Targets(Type type, Type attributeType)
		{
			return SerializationUtilities.GetTypeMap(type).GetTypeResolutionParameters(attributeType).Select(p => p.Target).Distinct().ToArray();
		}

		[Test]
		public void BaseTypeMapContainsWholeHierarchy()
		{
			CollectionAssert.AreEquivalent(new[] { typeof(TrMovie), typeof(TrSeries), typeof(TrMiniSeries) }, Targets(typeof(TrProduction), typeof(JsonTypeAttribute)));
			CollectionAssert.AreEquivalent(new[] { typeof(TrMovie), typeof(TrSeries), typeof(TrMiniSeries) }, Targets(typeof(TrProduction), typeof(XmlTypeAttribute)));
		}

		[Test]
		public void SubTypeMapContainsNoSiblings()
		{
			CollectionAssert.AreEquivalent(new[] { typeof(TrMovie) }, Targets(typeof(TrMovie), typeof(JsonTypeAttribute)));
			CollectionAssert.AreEquivalent(new[] { typeof(TrSeries), typeof(TrMiniSeries) }, Targets(typeof(TrMiniSeries), typeof(JsonTypeAttribute)));
		}

		[Test]
		public void InterfaceMapContainsImplementations()
		{
			CollectionAssert.AreEquivalent(new[] { typeof(TrShapeImpl) }, Targets(typeof(ITrShape), typeof(JsonTypeAttribute)));
			CollectionAssert.AreEquivalent(new[] { typeof(TrShapeImpl) }, Targets(typeof(TrShapeImpl), typeof(JsonTypeAttribute)));
		}

		[Test]
		public void UnrelatedTypesHaveNoParameters()
		{
			Assert.IsEmpty(Targets(typeof(string), typeof(JsonTypeAttribute)));
			Assert.IsEmpty(Targets(typeof(int), typeof(XmlTypeAttribute)));
		}

		[Test]
		public void JsonResolvesTypesFromBaseType()
		{
			TrProduction movie = JsonProcessor.Deserialize<TrProduction>(JsonProcessor.Serialize(new TrMovie() { title = "M", length = 90 }));
			Assert.IsInstanceOf<TrMovie>(movie);
			Assert.AreEqual(90, ((TrMovie)movie).length);
			Assert.AreEqual("M", movie.title);

			Assert.IsInstanceOf<TrSeries>(JsonProcessor.Deserialize<TrProduction>(JsonProcessor.Serialize(new TrSeries() { seasons = 2 })));
			Assert.IsInstanceOf<TrShapeImpl>(JsonProcessor.Deserialize<ITrShape>(JsonProcessor.Serialize(new TrShapeImpl() { corners = 4 })));
		}

		[Test]
		public void JsonResolvesTypesDeclaredOnIntermediateTypes()
		{
			string json = JsonProcessor.Serialize(new TrMiniSeries() { seasons = 1 });
			StringAssert.Contains("\"mini\"", json);
			StringAssert.DoesNotContain("\"series\"", json);
			Assert.IsInstanceOf<TrMiniSeries>(JsonProcessor.Deserialize<TrProduction>(json));
			Assert.IsInstanceOf<TrMiniSeries>(JsonProcessor.Deserialize<TrSeries>(json));
		}

		[Test]
		public void JsonResolvesTypesDeclaredOnSubTypeItself()
		{
			string json = JsonProcessor.Serialize(new TrCar() { wheels = 4 });
			StringAssert.Contains("\"car\"", json);
			TrVehicle result = JsonProcessor.Deserialize<TrVehicle>(json);
			Assert.IsInstanceOf<TrCar>(result);
			Assert.AreEqual(4, ((TrCar)result).wheels);
		}

		[Test]
		public void XmlResolvesTypesFromBaseType()
		{
			string movieXml = XmlProcessor.Serialize(new TrMovie() { title = "M", length = 90 });
			StringAssert.Contains("TrMovie", movieXml);
			TrProduction movie = XmlProcessor.Deserialize<TrProduction>(movieXml);
			Assert.IsInstanceOf<TrMovie>(movie);
			Assert.AreEqual(90, ((TrMovie)movie).length);

			string seriesXml = XmlProcessor.Serialize(new TrSeries() { seasons = 2 });
			StringAssert.Contains("<Kind>series</Kind>", seriesXml);
			Assert.IsInstanceOf<TrSeries>(XmlProcessor.Deserialize<TrProduction>(seriesXml));

			Assert.IsInstanceOf<TrShapeImpl>(XmlProcessor.Deserialize<ITrShape>(XmlProcessor.Serialize(new TrShapeImpl() { corners = 4 })));
		}

		[Test]
		public void XmlResolvesTypesDeclaredOnIntermediateTypes()
		{
			string xml = XmlProcessor.Serialize(new TrMiniSeries() { seasons = 1 });
			StringAssert.Contains("<Kind>mini</Kind>", xml);
			Assert.IsInstanceOf<TrMiniSeries>(XmlProcessor.Deserialize<TrProduction>(xml));
		}

		[Test]
		public void XmlResolvesTypesDeclaredOnSubTypeItself()
		{
			string xml = XmlProcessor.Serialize(new TrCar() { wheels = 4 });
			StringAssert.Contains("\"car\"", xml);
			Assert.IsInstanceOf<TrCar>(XmlProcessor.Deserialize<TrVehicle>(xml));
		}
	}

	/// <summary>
	/// Kept apart from the other type resolution tests: the original implementation needs minutes for these.
	/// </summary>
	public class TypeResolutionPerformanceTest
	{
		[Test]
		public void TypeResolutionLookupOnWidelyUsedTypesIsFast()
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			foreach (Type type in new[] { typeof(object), typeof(UnityEngine.Object), typeof(UnityEngine.MonoBehaviour), typeof(Attribute), typeof(Exception) })
			{
				SerializationUtilities.GetTypeMap(type).GetTypeResolutionParameters(typeof(JsonTypeAttribute));
				SerializationUtilities.GetTypeMap(type).GetTypeResolutionParameters(typeof(XmlTypeAttribute));
			}

			stopwatch.Stop();
			Assert.Less(stopwatch.ElapsedMilliseconds, 2000, $"Took {stopwatch.ElapsedMilliseconds}ms.");
		}

		[Test]
		public void ObjectMapContainsDeclaredTypes()
		{
			Type[] targets = SerializationUtilities.GetTypeMap(typeof(object)).GetTypeResolutionParameters(typeof(JsonTypeAttribute)).Select(p => p.Target).ToArray();
			CollectionAssert.Contains(targets, typeof(TypeResolutionTest.TrMovie));
			CollectionAssert.Contains(targets, typeof(TypeResolutionTest.TrCar));
		}
	}
}
