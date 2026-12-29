using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using ImpossibleOdds.Xml.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests the XML enum processor: it reads the value of an element, besides the text of an attribute.
	/// Reading names, aliases and numbers from text is the base enum processor's, covered by the EnumProcessorTest of the serialization tests.
	/// The checks against definitions that aren't XML definitions are covered by <see cref="XmlProcessorDefinitionTest"/>.
	/// </summary>
	public class XmlEnumProcessorTest
	{
		public enum Plain
		{
			A,
			B
		}

		[XmlEnumString]
		public enum Named
		{
			First,

			[XmlEnumAlias("second-value")]
			Second
		}

		[XmlObject]
		public class EnumOwner
		{
			[XmlElement]
			public Plain PlainElement;

			[XmlAttribute]
			public Plain PlainAttribute;

			[XmlElement]
			public Named NamedElement;

			[XmlAttribute]
			public Named NamedAttribute;
		}

		private static XmlEnumProcessor CreateProcessor()
		{
			return new XmlEnumProcessor
			{
				AliasFeature = new EnumAliasFeature<XmlEnumStringAttribute, XmlEnumAliasAttribute>()
			};
		}

		private static object Deserialize(Type targetType, object data)
		{
			Assert.IsTrue(CreateProcessor().TryDeserialize(targetType, data, new SerializationContext(new XmlSerializationDefinition()), out object result));
			return result;
		}

		[Test]
		public void ReadsTheValueOfAnElement()
		{
			Assert.AreEqual(Plain.B, Deserialize(typeof(Plain), new XElement("Value", "B")));
			Assert.AreEqual(Plain.B, Deserialize(typeof(Plain), new XElement("Value", "1")), "A number in the element is read as the underlying value.");
			Assert.AreEqual(Named.Second, Deserialize(typeof(Named), new XElement("Value", "second-value")));
		}

		[Test]
		public void UnknownNameInAnElementThrows()
		{
			Assert.Throws<SerializationException>(() => Deserialize(typeof(Plain), new XElement("Value", "C")));
			Assert.Throws<SerializationException>(() => Deserialize(typeof(Named), new XElement("Value", "unknown")));
		}

		[Test]
		public void OnlyEnumTargetsAreAccepted()
		{
			XmlEnumProcessor processor = CreateProcessor();
			XmlSerializationDefinition definition = new XmlSerializationDefinition();

			Assert.IsTrue(processor.CanDeserialize(typeof(Plain), new XElement("Value", "A"), definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(string), new XElement("Value", "A"), definition), "The joined text of an element is only read for an enum.");
			Assert.IsFalse(processor.CanDeserialize(typeof(Plain), null, definition));
		}

		[Test]
		public void MembersRoundTripThroughDocument()
		{
			EnumOwner value = new EnumOwner { PlainElement = Plain.B, PlainAttribute = Plain.B, NamedElement = Named.Second, NamedAttribute = Named.First };

			string xml = XmlProcessor.Serialize(value);
			StringAssert.Contains("<NamedElement>second-value</NamedElement>", xml);
			StringAssert.Contains("NamedAttribute=\"First\"", xml);

			EnumOwner result = XmlProcessor.Deserialize<EnumOwner>(xml);
			Assert.AreEqual(value.PlainElement, result.PlainElement);
			Assert.AreEqual(value.PlainAttribute, result.PlainAttribute);
			Assert.AreEqual(value.NamedElement, result.NamedElement);
			Assert.AreEqual(value.NamedAttribute, result.NamedAttribute);
		}

		[Test]
		public void EmptyValueThrows()
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<EnumOwner>("<EnumOwner><NamedElement></NamedElement></EnumOwner>"));
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<EnumOwner>("<EnumOwner PlainAttribute=\"\" />"));
		}

		[Test]
		public void CombinationOfNonFlagsValuesThrows()
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<EnumOwner>("<EnumOwner><PlainElement>A, B</PlainElement></EnumOwner>"));
		}
	}
}
