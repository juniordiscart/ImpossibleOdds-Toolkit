using System;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using ImpossibleOdds.Xml.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// XmlCData members are written in a CDATA section: strings as they are, byte arrays as Base64 text,
	/// and any other value in binary form as Base64 text. Null members are covered by <see cref="XmlNullMemberTest"/>.
	/// </summary>
	public class XmlCDataProcessorTest
	{
		[XmlObject]
		public class CDataOwner
		{
			[XmlCData]
			public string Text;

			[XmlCData]
			public byte[] Bytes;

			[XmlCData]
			public int[] Numbers;
		}

		private static ISerializationDefinition CDataDefinition => new XmlSerializationDefinition().CDataSerializationDefinition;

		private static string GetCData(XElement root, string memberName)
		{
			XCData cdata = root.Element(memberName).Nodes().OfType<XCData>().SingleOrDefault();
			Assert.IsNotNull(cdata, $"The member {memberName} is expected to be written in a CDATA section.");
			return cdata.Value;
		}

		[Test]
		public void MembersAreWrittenInACDataSectionAndReadBack()
		{
			CDataOwner value = new CDataOwner { Text = "a < b & ]] >", Bytes = new byte[] { 0, 1, 254, 255 }, Numbers = new[] { 4, 5 } };

			string xml = XmlProcessor.Serialize(value);
			XElement root = XDocument.Parse(xml).Root;
			Assert.AreEqual(value.Text, GetCData(root, nameof(CDataOwner.Text)), "A string is kept as it is.");
			Assert.AreEqual(Convert.ToBase64String(value.Bytes), GetCData(root, nameof(CDataOwner.Bytes)), "A byte array is written as Base64 text.");
			Assert.DoesNotThrow(() => Convert.FromBase64String(GetCData(root, nameof(CDataOwner.Numbers))), "Any other value is written as Base64 text.");

			CDataOwner result = XmlProcessor.Deserialize<CDataOwner>(xml);
			Assert.AreEqual(value.Text, result.Text);
			CollectionAssert.AreEqual(value.Bytes, result.Bytes);
			CollectionAssert.AreEqual(value.Numbers, result.Numbers);
		}

		[Test]
		public void InvalidBase64ThrowsAnXmlException()
		{
			Assert.Throws<XmlException>(() => XmlProcessor.Deserialize<CDataOwner>("<CDataOwner><Numbers><![CDATA[not base64!]]></Numbers></CDataOwner>"));
			Assert.Throws<XmlException>(() => XmlProcessor.Deserialize<CDataOwner>("<CDataOwner><Bytes><![CDATA[not base64!]]></Bytes></CDataOwner>"));
		}

		[Test]
		public void ResultOfAnotherTypeThrowsASerializationException()
		{
			// Valid CDATA that doesn't fit the member is a data problem, not an XML one.
			XmlCDataProcessor processor = new XmlCDataProcessor();
			SerializationContext context = new SerializationContext(CDataDefinition);
			Assert.IsTrue(processor.TrySerialize(new[] { 1, 2, 3 }, context, out object serialized));

			Assert.Throws<SerializationException>(() => processor.TryDeserialize(typeof(string[]), serialized, context, out _));
		}

		[Test]
		public void OnlyTextAndBytesAreAcceptedAsData()
		{
			// The CDATA definition isn't an XML definition, and is the one this processor works with.
			XmlCDataProcessor processor = new XmlCDataProcessor();
			ISerializationDefinition definition = CDataDefinition;

			Assert.IsTrue(processor.CanSerialize("text", definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(string), "text", definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(byte[]), new byte[0], definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(string), null, definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(int), 5, definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(string), new XElement("e"), definition));
		}

		[Test]
		public void ChecksRequireADefinitionAndATargetType()
		{
			XmlCDataProcessor processor = new XmlCDataProcessor();

			Assert.Throws<ArgumentNullException>(() => processor.CanSerialize("text", null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(typeof(string), "text", null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(null, "text", CDataDefinition));
		}
	}
}
