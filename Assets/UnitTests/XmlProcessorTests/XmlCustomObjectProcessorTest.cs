using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlCustomObjectProcessorTest
	{
		[XmlObject]
		public class MemberKinds
		{
			[XmlAttribute]
			public string Attribute;

			[XmlAttribute]
			public int Number;

			[XmlElement]
			public string Element;

			[XmlListElement(EntryName = "Item")]
			public List<int> List;

			[XmlCData]
			public string CData;
		}

		[XmlObject]
		public class RequiredMember
		{
			[XmlElement, XmlRequired]
			public string Value;
		}

		private static MemberKinds CreateFilled()
		{
			return new MemberKinds
			{
				Attribute = "attribute",
				Number = 42,
				Element = "element",
				List = new List<int> { 1, 2, 3 },
				CData = "cdata"
			};
		}

		[Test]
		public void NullListMemberIsLeftOut()
		{
			MemberKinds source = CreateFilled();
			source.List = null;

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(new XmlSerializationDefinition()));

			Assert.IsNull(serialized.Element("List"));
			Assert.IsNotNull(serialized.Element("Element"));
		}

		[Test]
		public void NullAttributeMemberIsLeftOut()
		{
			MemberKinds source = CreateFilled();
			source.Attribute = null;

			XElement serialized = Serializer.Serialize<XElement>(source, new SerializationContext(new XmlSerializationDefinition()));

			Assert.IsNull(serialized.Attribute("Attribute"));
			Assert.IsNotNull(serialized.Attribute("Number"));
		}

		[Test]
		public void NullMembersRoundTripAsNull()
		{
			MemberKinds source = CreateFilled();
			source.Attribute = null;
			source.List = null;

			string xml = XmlProcessor.Serialize(source);
			MemberKinds result = XmlProcessor.Deserialize<MemberKinds>(xml);

			Assert.IsNull(result.Attribute);
			Assert.IsNull(result.List);
			Assert.AreEqual(42, result.Number);
			Assert.AreEqual("element", result.Element);
			Assert.AreEqual("cdata", result.CData);
		}

		[Test]
		public void MissingMembersKeepExistingValues()
		{
			MemberKinds target = CreateFilled();

			XmlProcessor.Deserialize(target, "<MemberKinds />");

			Assert.AreEqual("attribute", target.Attribute);
			Assert.AreEqual(42, target.Number);
			Assert.AreEqual("element", target.Element);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, target.List);
			Assert.AreEqual("cdata", target.CData);
		}

		[Test]
		public void MissingMembersKeepExistingValuesWhenOthersArePresent()
		{
			MemberKinds target = CreateFilled();

			XmlProcessor.Deserialize(target, "<MemberKinds Number=\"7\"><Element>changed</Element></MemberKinds>");

			Assert.AreEqual(7, target.Number);
			Assert.AreEqual("changed", target.Element);
			Assert.AreEqual("attribute", target.Attribute);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, target.List);
			Assert.AreEqual("cdata", target.CData);
		}

		[Test]
		public void PresentMembersOverwriteExistingValues()
		{
			MemberKinds target = CreateFilled();

			XmlProcessor.Deserialize(target, "<MemberKinds Attribute=\"a\" Number=\"1\"><Element>e</Element><List><Item>9</Item></List><CData><![CDATA[c]]></CData></MemberKinds>");

			Assert.AreEqual("a", target.Attribute);
			Assert.AreEqual(1, target.Number);
			Assert.AreEqual("e", target.Element);
			CollectionAssert.AreEqual(new[] { 9 }, target.List);
			Assert.AreEqual("c", target.CData);
		}

		[Test]
		public void MissingRequiredMemberStillThrows()
		{
			Assert.That(() => XmlProcessor.Deserialize<RequiredMember>("<RequiredMember><Other /></RequiredMember>"), Throws.Exception);
		}
	}
}
