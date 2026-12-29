using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests where the members of an XML object end up, how data is applied onto an existing object, and required members.
	/// Null members are covered by <see cref="XmlNullMemberTest"/>.
	/// </summary>
	public class XmlCustomObjectProcessorTest
	{
		[XmlObject]
		public class MemberKinds
		{
			[XmlAttribute]
			public string Attribute;

			[XmlAttribute("count")]
			public int Number;

			[XmlElement]
			public string Element;

			[XmlElement("renamed")]
			public string RenamedElement;

			[XmlListElement(EntryName = "Item")]
			public List<int> List;

			[XmlCData]
			public string CData;
		}

		[XmlObject]
		public class RequiredMembers
		{
			[XmlAttribute, XmlRequired]
			public string Attribute;

			[XmlElement, XmlRequired]
			public string Element;

			[XmlElement, XmlRequired(NullCheck = true)]
			public string NullChecked;
		}

		private static MemberKinds CreateFilled()
		{
			return new MemberKinds
			{
				Attribute = "attribute",
				Number = 42,
				Element = "element",
				RenamedElement = "renamed",
				List = new List<int> { 1, 2, 3 },
				CData = "cdata"
			};
		}

		[Test]
		public void MembersArePlacedAndNamedAfterTheirAttribute()
		{
			XElement root = XDocument.Parse(XmlProcessor.Serialize(CreateFilled())).Root;

			// Without a key, the member's name is used.
			Assert.AreEqual("attribute", (string)root.Attribute("Attribute"));
			Assert.AreEqual("42", (string)root.Attribute("count"));
			Assert.IsNull(root.Element("Attribute"), "An XmlAttribute member is not written as an element.");

			Assert.AreEqual("element", (string)root.Element("Element"));
			Assert.AreEqual("renamed", (string)root.Element("renamed"));
			Assert.IsNull(root.Attribute("Element"), "An XmlElement member is not written as an attribute.");

			CollectionAssert.AreEqual(new[] { "Item", "Item", "Item" }, root.Element("List").Elements().Select(e => e.Name.LocalName));
			CollectionAssert.AreEqual(new[] { "1", "2", "3" }, root.Element("List").Elements().Select(e => e.Value));

			XCData cdata = root.Element("CData").Nodes().OfType<XCData>().SingleOrDefault();
			Assert.IsNotNull(cdata, "An XmlCData member is written as a CDATA section.");
			Assert.AreEqual("cdata", cdata.Value);
		}

		[Test]
		public void DataOnlyChangesTheMembersItHolds()
		{
			MemberKinds target = CreateFilled();
			XmlProcessor.Deserialize(target, "<MemberKinds count=\"7\"><Element>changed</Element></MemberKinds>");

			Assert.AreEqual(7, target.Number);
			Assert.AreEqual("changed", target.Element);
			Assert.AreEqual("attribute", target.Attribute);
			Assert.AreEqual("renamed", target.RenamedElement);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, target.List);
			Assert.AreEqual("cdata", target.CData);

			XmlProcessor.Deserialize(target, "<MemberKinds Attribute=\"a\" count=\"1\"><Element>e</Element><renamed>r</renamed><List><Item>9</Item></List><CData><![CDATA[c]]></CData></MemberKinds>");

			Assert.AreEqual("a", target.Attribute);
			Assert.AreEqual(1, target.Number);
			Assert.AreEqual("e", target.Element);
			Assert.AreEqual("r", target.RenamedElement);
			CollectionAssert.AreEqual(new[] { 9 }, target.List);
			Assert.AreEqual("c", target.CData);
		}

		[TestCase("<RequiredMembers><Element>e</Element><NullChecked>n</NullChecked></RequiredMembers>", TestName = "InvalidRequiredMemberThrows(missing attribute)")]
		[TestCase("<RequiredMembers Attribute=\"a\"><NullChecked>n</NullChecked></RequiredMembers>", TestName = "InvalidRequiredMemberThrows(missing element)")]
		[TestCase("<RequiredMembers Attribute=\"a\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Element>e</Element><NullChecked xsi:nil=\"true\" /></RequiredMembers>", TestName = "InvalidRequiredMemberThrows(nil with null check)")]
		public void InvalidRequiredMemberThrows(string xml)
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<RequiredMembers>(xml));
		}

		[Test]
		public void NilRequiredMemberWithoutNullCheckIsRead()
		{
			// Without the null check, only the presence of the element is required.
			RequiredMembers result = XmlProcessor.Deserialize<RequiredMembers>("<RequiredMembers Attribute=\"a\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Element xsi:nil=\"true\" /><NullChecked>n</NullChecked></RequiredMembers>");

			Assert.AreEqual("a", result.Attribute);
			Assert.IsNull(result.Element);
			Assert.AreEqual("n", result.NullChecked);
		}
	}
}
