using System;
using System.IO;
using System.Text;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The text the XML processor writes: the document around the root object, the formatting options, and the overloads that write into existing text.
	/// The name of the root element is covered by <see cref="XmlRootNameTest"/>.
	/// </summary>
	public class XmlProcessorOutputTest
	{
		[XmlObject]
		public class Box
		{
			[XmlElement]
			public int Count;
		}

		public class Unmarked
		{
			[XmlElement]
			public int Count;
		}

		private const string XsiUrl = "http://www.w3.org/2001/XMLSchema-instance";

		[Test]
		public void DefaultOutputIsCompactWithAHeaderAndDeclaresXsiOnTheRoot()
		{
			string xml = XmlProcessor.Serialize(new Box { Count = 5 });

			StringAssert.StartsWith("<?xml", xml);
			StringAssert.DoesNotContain("\n", xml, "The output is compact by default.");
			Assert.AreEqual(XsiUrl, (string)XDocument.Parse(xml).Root.Attribute(XNamespace.Xmlns + "xsi"), "The xsi namespace is always declared on the root element.");
		}

		[Test]
		public void OptionsHideTheHeaderAndIndentTheOutput()
		{
			string xml = XmlProcessor.Serialize(new Box { Count = 5 }, new XmlOptions { HideHeader = true, CompactOutput = false });

			StringAssert.StartsWith("<Box", xml);
			StringAssert.Contains($"{Environment.NewLine}  <Count>5</Count>", xml);
			Assert.AreEqual(5, XmlProcessor.Deserialize<Box>(xml).Count);
		}

		[Test]
		public void StringBuilderAndTextWriterOverloadsAppendToEarlierContent()
		{
			XmlOptions options = new XmlOptions { HideHeader = true };
			string expected = XmlProcessor.Serialize(new Box { Count = 5 }, options);

			StringBuilder builder = new StringBuilder("earlier");
			XmlProcessor.Serialize(new Box { Count = 5 }, builder, options);
			Assert.AreEqual($"earlier{expected}", builder.ToString());

			using StringWriter writer = new StringWriter();
			writer.Write("earlier");
			XmlProcessor.Serialize(new Box { Count = 5 }, writer, options);
			Assert.AreEqual($"earlier{expected}", writer.ToString());
		}

		[Test]
		public void ObjectWithoutTheXmlObjectAttributeThrowsASerializationException()
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Serialize(new Unmarked { Count = 5 }));
		}
	}
}
