using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// XML writes infinity as INF and -INF, the notation of XML Schema, and must be able to read those back.
	/// </summary>
	public class XmlFloatSpecialValueTest
	{
		[XmlObject]
		public class Values
		{
			[XmlElement]
			public float FloatElement;

			[XmlAttribute]
			public float FloatAttribute;

			[XmlElement]
			public double DoubleElement;

			[XmlAttribute]
			public double DoubleAttribute;

			[XmlElement]
			public List<float> FloatList;
		}

		[TestCase(float.PositiveInfinity, double.PositiveInfinity)]
		[TestCase(float.NegativeInfinity, double.NegativeInfinity)]
		[TestCase(float.NaN, double.NaN)]
		public void SpecialValueRoundTrips(float floatValue, double doubleValue)
		{
			Values source = new Values
			{
				FloatElement = floatValue,
				FloatAttribute = floatValue,
				DoubleElement = doubleValue,
				DoubleAttribute = doubleValue,
				FloatList = new List<float> { floatValue }
			};

			Values result = XmlProcessor.Deserialize<Values>(XmlProcessor.Serialize(source));

			Assert.AreEqual(floatValue, result.FloatElement);
			Assert.AreEqual(floatValue, result.FloatAttribute);
			Assert.AreEqual(doubleValue, result.DoubleElement);
			Assert.AreEqual(doubleValue, result.DoubleAttribute);
			Assert.AreEqual(floatValue, result.FloatList[0]);
		}

		[Test]
		public void SpecialValuesAreWrittenInTheNotationOfXmlSchema()
		{
			XElement root = XDocument.Parse(XmlProcessor.Serialize(new Values { FloatElement = float.PositiveInfinity, FloatAttribute = float.NaN, DoubleElement = double.NegativeInfinity })).Root;
			Assert.AreEqual("INF", (string)root.Element(nameof(Values.FloatElement)));
			Assert.AreEqual("-INF", (string)root.Element(nameof(Values.DoubleElement)));
			Assert.AreEqual("NaN", (string)root.Attribute(nameof(Values.FloatAttribute)));
		}

		[Test]
		public void InfinityAsWrittenByDotNetIsStillRead()
		{
			Values result = XmlProcessor.Deserialize<Values>("<Values FloatAttribute=\"-Infinity\"><FloatElement>Infinity</FloatElement></Values>");
			Assert.AreEqual(float.PositiveInfinity, result.FloatElement);
			Assert.AreEqual(float.NegativeInfinity, result.FloatAttribute);
		}

		[TestCase("inf")]
		[TestCase("+INF")]
		[TestCase("INFINITE")]
		public void OtherSpellingsOfInfinityThrowASerializationException(string text)
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Values>($"<Values><FloatElement>{text}</FloatElement></Values>"));
		}

		[Test]
		public void NumberTooLargeForAFloatAttributeThrowsASerializationException()
		{
			// Elements, list entries and dictionary values are covered by the InvalidInputTest of the serialization tests. Attributes are read with a definition of their own.
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Values>("<Values FloatAttribute=\"1e40\" />"));
		}
	}
}
