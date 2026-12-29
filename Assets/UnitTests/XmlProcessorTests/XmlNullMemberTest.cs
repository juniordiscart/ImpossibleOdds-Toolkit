using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests how XML members with a null value are written and read. Elements follow the null value handling, like JSON members do,
	/// and an included null is written as a nil element. Attributes can't represent null, and are always left out.
	/// Null list entries and dictionary values are covered by <see cref="XmlNilTest"/>, parallel processing by <see cref="XmlParallelProcessingTest"/>.
	/// </summary>
	public class XmlNullMemberTest
	{
		[XmlObject]
		public class Owner
		{
			[XmlAttribute]
			public string Attribute;

			[XmlElement]
			public string Element;

			[XmlElement]
			public int? Number;

			[XmlElement]
			public int Count;

			[XmlListElement]
			public List<int> List;

			[XmlCData]
			public string CData;
		}

		[XmlObject]
		public class Overrides
		{
			[XmlElement(NullValueHandling = NullValueHandling.Include)]
			public string IncludedElement;

			[XmlElement(NullValueHandling = NullValueHandling.Ignore)]
			public string IgnoredElement;

			[XmlListElement(NullValueHandling = NullValueHandling.Include)]
			public List<int> IncludedList;

			[XmlListElement(NullValueHandling = NullValueHandling.Ignore)]
			public List<int> IgnoredList;

			[XmlCData(NullValueHandling = NullValueHandling.Include)]
			public string IncludedCData;

			[XmlCData(NullValueHandling = NullValueHandling.Ignore)]
			public string IgnoredCData;

			[XmlElement(NullValueHandling = NullValueHandling.Ignore), XmlRequired]
			public string RequiredWins;
		}

		[XmlObject]
		public class Position
		{
			[XmlElement]
			public UnityEngine.Vector3 Value;
		}

		[XmlObject]
		public class RequiredAttribute
		{
			[XmlAttribute, XmlRequired]
			public string Value;
		}

		[XmlObject]
		public class NullCheckedElement
		{
			[XmlElement, XmlRequired(NullCheck = true)]
			public string Value;
		}

		private const string XsiNamespace = "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"";

		private static bool IsNil(XElement element)
		{
			return (element != null) && ((string)element.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance")) == "true");
		}

		private static XmlOptions IgnoreNulls()
		{
			return new XmlOptions { SerializationDefinition = new XmlSerializationDefinition { NullValueHandling = NullValueHandling.Ignore } };
		}

		private static XElement SerializeToElement(object source, XmlOptions options = null)
		{
			return XDocument.Parse(XmlProcessor.Serialize(source, options)).Root;
		}

		#region Writing
		[Test]
		public void NullElementsAreWrittenAsNilByDefault()
		{
			XElement root = SerializeToElement(new Owner());

			Assert.IsTrue(IsNil(root.Element("Element")));
			Assert.IsTrue(IsNil(root.Element("Number")));
			Assert.IsTrue(IsNil(root.Element("List")));
			Assert.IsTrue(IsNil(root.Element("CData")));
			Assert.IsNull(root.Attribute("Attribute"), "An attribute can't represent null.");
		}

		[Test]
		public void NullElementsAreLeftOutWhenIgnored()
		{
			XElement root = SerializeToElement(new Owner(), IgnoreNulls());

			Assert.IsNull(root.Element("Element"));
			Assert.IsNull(root.Element("Number"));
			Assert.IsNull(root.Element("List"));
			Assert.IsNull(root.Element("CData"));
			Assert.IsNotNull(root.Element("Count"));
		}

		[Test]
		public void MemberHandlingOverridesTheDefinition([Values(NullValueHandling.Include, NullValueHandling.Ignore)] NullValueHandling definitionHandling)
		{
			XmlOptions options = new XmlOptions { SerializationDefinition = new XmlSerializationDefinition { NullValueHandling = definitionHandling } };
			XElement root = SerializeToElement(new Overrides(), options);

			Assert.IsTrue(IsNil(root.Element("IncludedElement")));
			Assert.IsNull(root.Element("IgnoredElement"));
			Assert.IsTrue(IsNil(root.Element("IncludedList")));
			Assert.IsNull(root.Element("IgnoredList"));
			Assert.IsTrue(IsNil(root.Element("IncludedCData")));
			Assert.IsNull(root.Element("IgnoredCData"));
			Assert.IsTrue(IsNil(root.Element("RequiredWins")), "A required member is always written.");
		}

		[Test]
		public void NullRequiredAttributeThrowsWhenWritten()
		{
			// Leaving it out would fail its own required check when read, and an attribute can't represent null.
			Assert.Throws<XmlException>(() => XmlProcessor.Serialize(new RequiredAttribute()));
		}

		[Test]
		public void NullCheckedRequiredElementThrowsWhenWritten()
		{
			Assert.Throws<SerializationException>(() => XmlProcessor.Serialize(new NullCheckedElement()));
		}
		#endregion

		#region Reading
		[TestCase("true")]
		[TestCase("1")]
		public void NilElementsClearExistingValues(string nilValue)
		{
			// Unlike a missing element, a nil element is present in the data. XML Schema spells true as "true" or "1".
			Owner target = new Owner { Element = "old", Number = 1, List = new List<int> { 1 }, CData = "old" };
			XmlProcessor.Deserialize(target, $"<Owner {XsiNamespace}><Element xsi:nil=\"{nilValue}\" /><Number xsi:nil=\"{nilValue}\" /><List xsi:nil=\"{nilValue}\" /><CData xsi:nil=\"{nilValue}\" /></Owner>");

			Assert.IsNull(target.Element);
			Assert.IsNull(target.Number);
			Assert.IsNull(target.List);
			Assert.IsNull(target.CData);
		}

		[Test]
		public void EmptyValuesAreNotWrittenOrReadAsNil()
		{
			Owner source = new Owner { Element = string.Empty, List = new List<int>() };

			string xml = XmlProcessor.Serialize(source);
			XElement root = XDocument.Parse(xml).Root;
			Assert.IsFalse(IsNil(root.Element("Element")));
			Assert.IsFalse(IsNil(root.Element("List")));

			Owner result = XmlProcessor.Deserialize<Owner>(xml);
			Assert.AreEqual(string.Empty, result.Element);
			Assert.IsNotNull(result.List);
			Assert.IsEmpty(result.List);
		}

		[Test]
		public void NilIntoValueTypeMemberThrows()
		{
			SerializationException exception = Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Owner>($"<Owner {XsiNamespace}><Count xsi:nil=\"true\" /></Owner>"));
			StringAssert.Contains("'Count'", exception.Message, "The error names the member.");
		}

		[Test]
		public void CDataElementWithoutACDataSectionReadsAsNull()
		{
			Owner target = new Owner { CData = "old" };
			XmlProcessor.Deserialize(target, "<Owner><CData /></Owner>");
			Assert.IsNull(target.CData);
		}

		[Test]
		public void NilUnityComponentThrows()
		{
			XElement root = SerializeToElement(new Position { Value = new UnityEngine.Vector3(1, 2, 3) });
			XElement component = root.Element("Value").Element("x");
			Assert.IsNotNull(component, "Unity types are written as elements by default.");
			component.RemoveNodes();
			component.SetAttributeValue(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"), "true");

			SerializationException exception = Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Position>(root.ToString()));
			StringAssert.Contains("'x'", exception.Message);
		}
		#endregion
	}
}
