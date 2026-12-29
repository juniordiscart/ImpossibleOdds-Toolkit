using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlTypeInsertionTest
	{
		private static readonly XName XsiType = XNamespace.Get("http://www.w3.org/2001/XMLSchema-instance") + "type";

		[XmlEnumString]
		public enum XtKind
		{
			Series,
			Limited
		}

		// Series are marked in a "Kind" element with an enum value, movies in the default xsi:type attribute.
		[XmlType(typeof(XtMovie), Value = "movie"),
		 XmlType(typeof(XtSeries), Value = XtKind.Series, KeyOverride = "Kind", SetAsElement = true)]
		[XmlObject]
		public class XtProduction
		{
			[XmlElement]
			public string Title;
		}

		// Shares the key of its parent: only the most specific value should be written.
		[XmlType(typeof(XtShort), Value = "short")]
		[XmlObject]
		public class XtMovie : XtProduction
		{ }

		[XmlObject]
		public class XtShort : XtMovie
		{ }

		// Has no type attribute of its own: it should be marked as its closest marked ancestor.
		[XmlObject]
		public class XtDirectorsCut : XtMovie
		{ }

		// Uses a different key than its parent for one sub-type, and the same element key for another.
		[XmlType(typeof(XtMiniSeries), Value = "mini"),
		 XmlType(typeof(XtLimitedSeries), Value = XtKind.Limited, KeyOverride = "Kind", SetAsElement = true)]
		[XmlObject]
		public class XtSeries : XtProduction
		{ }

		[XmlObject]
		public class XtMiniSeries : XtSeries
		{ }

		[XmlObject]
		public class XtLimitedSeries : XtSeries
		{ }

		// Declared on the sub-type itself, pointing back to its base type.
		[XmlObject]
		public class XtVehicle
		{ }

		[XmlType(typeof(XtVehicle), Value = "car")]
		[XmlObject]
		public class XtCar : XtVehicle
		{ }

		// The type information is written by one of the members already.
		[XmlType(typeof(XtTagged), Value = "tagged", KeyOverride = "Kind")]
		[XmlObject]
		public class XtTaggedBase
		{ }

		[XmlObject]
		public class XtTagged : XtTaggedBase
		{
			[XmlAttribute("Kind")]
			public string Kind = "tagged";
		}

		[XmlObject]
		public class XtHolder
		{
			[XmlElement]
			public XtProduction Item;

			[XmlElement]
			public List<XtProduction> Items;

			[XmlElement]
			public XtVehicle Vehicle;

			[XmlElement]
			public XtTaggedBase Tagged;
		}

		private static XElement SerializeItem(XtProduction item)
		{
			XElement serialized = Serializer.Serialize<XElement>(new XtHolder { Item = item }, new SerializationContext(new XmlSerializationDefinition()));
			return serialized.Element("Item");
		}

		private static XtHolder RoundTrip(XtHolder source)
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			return (XtHolder)Serializer.Deserialize(typeof(XtHolder), Serializer.Serialize<XElement>(source, new SerializationContext(definition)), new SerializationContext(definition));
		}

		[Test]
		public void DirectlyMarkedTypeWritesItsMarker()
		{
			XElement item = SerializeItem(new XtMovie());

			Assert.AreEqual("movie", (string)item.Attribute(XsiType));
			Assert.IsNull(item.Element("Kind"));
		}

		[Test]
		public void UnmarkedSubTypeIsWrittenAndReadAsItsClosestMarkedAncestor()
		{
			XElement item = SerializeItem(new XtDirectorsCut());
			Assert.AreEqual("movie", (string)item.Attribute(XsiType));

			XtHolder result = RoundTrip(new XtHolder { Item = new XtDirectorsCut { Title = "cut" } });
			Assert.AreEqual(typeof(XtMovie), result.Item.GetType());
			Assert.AreEqual("cut", result.Item.Title);
		}

		[Test]
		public void SharedKeyWritesMostSpecificMarkerOnce()
		{
			XElement item = SerializeItem(new XtShort());

			Assert.AreEqual(1, item.Attributes(XsiType).Count());
			Assert.AreEqual("short", (string)item.Attribute(XsiType));
		}

		[Test]
		public void SharedElementKeyWritesMostSpecificMarkerOnce()
		{
			XElement item = SerializeItem(new XtLimitedSeries());

			Assert.AreEqual(1, item.Elements("Kind").Count());
			Assert.AreEqual("Limited", (string)item.Element("Kind"));
		}

		[Test]
		public void DifferentKeysWriteAMarkerPerKey()
		{
			XElement item = SerializeItem(new XtMiniSeries());

			// The parent's enum marker is written next to the child's own marker.
			Assert.AreEqual("Series", (string)item.Element("Kind"));
			Assert.AreEqual("mini", (string)item.Attribute(XsiType));
		}

		[Test]
		public void HierarchyRoundTripsToExactTypes()
		{
			XtHolder result = RoundTrip(new XtHolder
			{
				Items = new List<XtProduction> { new XtProduction(), new XtMovie(), new XtShort(), new XtSeries(), new XtMiniSeries(), new XtLimitedSeries() }
			});

			CollectionAssert.AreEqual(
				new[] { typeof(XtProduction), typeof(XtMovie), typeof(XtShort), typeof(XtSeries), typeof(XtMiniSeries), typeof(XtLimitedSeries) },
				result.Items.Select(i => i.GetType()));
		}

		[Test]
		public void TypeDeclaredOnSubTypeItselfRoundTrips()
		{
			XElement serialized = Serializer.Serialize<XElement>(new XtHolder { Vehicle = new XtCar() }, new SerializationContext(new XmlSerializationDefinition()));
			Assert.AreEqual("car", (string)serialized.Element("Vehicle").Attribute(XsiType));

			XtHolder result = RoundTrip(new XtHolder { Vehicle = new XtCar() });
			Assert.IsInstanceOf<XtCar>(result.Vehicle);
		}

		[Test]
		public void MarkerWrittenByMemberIsKept()
		{
			XElement serialized = Serializer.Serialize<XElement>(new XtHolder { Tagged = new XtTagged { Kind = "tagged" } }, new SerializationContext(new XmlSerializationDefinition()));
			XElement tagged = serialized.Element("Tagged");

			Assert.AreEqual(1, tagged.Attributes("Kind").Count());
			Assert.AreEqual("tagged", (string)tagged.Attribute("Kind"));
			Assert.IsInstanceOf<XtTagged>(RoundTrip(new XtHolder { Tagged = new XtTagged() }).Tagged);
		}

		[Test]
		public void NullValueWritesNoMarker()
		{
			XElement item = SerializeItem(null);
			Assert.IsNull(item.Attribute(XsiType));
		}
	}
}
