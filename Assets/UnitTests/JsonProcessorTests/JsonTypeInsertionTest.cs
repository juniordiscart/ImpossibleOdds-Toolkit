using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The JSON counterpart of the XML type insertion tests: both serializers should mark types the same way.
	/// </summary>
	public class JsonTypeInsertionTest
	{
		private const string TypeKey = JsonSerializationDefinition.JsonDefaultTypeKey;

		// Series are marked under a "Kind" key, movies under the default key.
		[JsonType(typeof(JtMovie), Value = "movie"),
		 JsonType(typeof(JtSeries), Value = "series", KeyOverride = "Kind")]
		[JsonObject]
		public class JtProduction
		{
			[JsonField]
			public string Title;
		}

		// Shares the key of its parent: only the most specific value should be written.
		[JsonType(typeof(JtShort), Value = "short")]
		[JsonObject]
		public class JtMovie : JtProduction
		{ }

		[JsonObject]
		public class JtShort : JtMovie
		{ }

		// Has no type attribute of its own: it should be marked as its closest marked ancestor.
		[JsonObject]
		public class JtDirectorsCut : JtMovie
		{ }

		// Uses a different key than its parent: both markers should be written.
		[JsonType(typeof(JtMiniSeries), Value = "mini")]
		[JsonObject]
		public class JtSeries : JtProduction
		{ }

		[JsonObject]
		public class JtMiniSeries : JtSeries
		{ }

		[JsonObject]
		public class JtHolder
		{
			[JsonField]
			public JtProduction Item;

			[JsonField]
			public List<JtProduction> Items;
		}

		private static IDictionary SerializeItem(JtProduction item)
		{
			IDictionary serialized = (IDictionary)Serializer.Serialize(new JtHolder { Item = item }, new SerializationContext(new JsonSerializationDefinition()));
			return (IDictionary)serialized["Item"];
		}

		private static JtHolder RoundTrip(JtHolder source)
		{
			return JsonProcessor.Deserialize<JtHolder>(JsonProcessor.Serialize(source));
		}

		[Test]
		public void DirectlyMarkedTypeWritesItsMarker()
		{
			IDictionary item = SerializeItem(new JtMovie());

			Assert.AreEqual("movie", item[TypeKey]);
			Assert.IsFalse(item.Contains("Kind"));
		}

		[Test]
		public void UnmarkedSubTypeWritesClosestAncestorMarker()
		{
			Assert.AreEqual("movie", SerializeItem(new JtDirectorsCut())[TypeKey]);
		}

		[Test]
		public void UnmarkedSubTypeResolvesToClosestAncestor()
		{
			JtHolder result = RoundTrip(new JtHolder { Item = new JtDirectorsCut { Title = "cut" } });

			Assert.IsInstanceOf<JtMovie>(result.Item);
			Assert.AreEqual("cut", result.Item.Title);
		}

		[Test]
		public void SharedKeyWritesMostSpecificMarker()
		{
			Assert.AreEqual("short", SerializeItem(new JtShort())[TypeKey]);
		}

		[Test]
		public void DifferentKeysWriteAMarkerPerKey()
		{
			IDictionary item = SerializeItem(new JtMiniSeries());

			Assert.AreEqual("series", item["Kind"]);
			Assert.AreEqual("mini", item[TypeKey]);
		}

		[Test]
		public void HierarchyRoundTripsToExactTypes()
		{
			JtHolder result = RoundTrip(new JtHolder
			{
				Items = new List<JtProduction> { new JtProduction(), new JtMovie(), new JtShort(), new JtSeries(), new JtMiniSeries() }
			});

			CollectionAssert.AreEqual(
				new[] { typeof(JtProduction), typeof(JtMovie), typeof(JtShort), typeof(JtSeries), typeof(JtMiniSeries) },
				result.Items.Select(i => i.GetType()));
		}
	}
}
