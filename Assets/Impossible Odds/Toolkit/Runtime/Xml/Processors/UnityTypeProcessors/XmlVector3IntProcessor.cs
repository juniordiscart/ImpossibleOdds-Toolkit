using System.Xml;
using System.Xml.Linq;
using UnityEngine;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlVector3IntAttributesProcessor : UnityPrimitiveXmlAttributesProcessor<Vector3Int>
	{
		private static readonly string[] XYZ = {"x", "y", "z"};

		public override string[] Keys => XYZ;

		protected override XElement Serialize(Vector3Int value)
		{
			XElement xmlElement = CreateElement();
			xmlElement.SetAttributeValue(XYZ[0], value.x);
			xmlElement.SetAttributeValue(XYZ[1], value.y);
			xmlElement.SetAttributeValue(XYZ[2], value.z);
			return xmlElement;
		}

		protected override Vector3Int Deserialize(XElement xmlData)
		{
			return new Vector3Int(
				XmlConvert.ToInt32(xmlData.Attribute(XYZ[0]).Value),
				XmlConvert.ToInt32(xmlData.Attribute(XYZ[1]).Value),
				XmlConvert.ToInt32(xmlData.Attribute(XYZ[2]).Value)
			);
		}
	}

	public class XmlVector3IntElementsProcessor : UnityPrimitiveXmlElementsProcessor<Vector3Int>
	{
		private static readonly string[] XYZ = {"x", "y", "z"};

		public override string[] Keys => XYZ;

		protected override XElement Serialize(Vector3Int value)
		{
			XElement xElement = CreateElement();
			xElement.Add(new XElement(XYZ[0], value.x));
			xElement.Add(new XElement(XYZ[1], value.y));
			xElement.Add(new XElement(XYZ[2], value.z));

			return xElement;
		}

		protected override Vector3Int Deserialize(XElement xmlData)
		{
			return new Vector3Int(
				XmlConvert.ToInt32(xmlData.Element(XYZ[0]).Value),
				XmlConvert.ToInt32(xmlData.Element(XYZ[1]).Value),
				XmlConvert.ToInt32(xmlData.Element(XYZ[2]).Value)
			);
		}
	}

	public class XmlVector3IntProcessor : UnityPrimitiveXmlSwitchProcessor<XmlVector3IntAttributesProcessor, XmlVector3IntElementsProcessor, Vector3Int>
	{
		public XmlVector3IntProcessor(XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: this(new XmlVector3IntAttributesProcessor(), new XmlVector3IntElementsProcessor(), preferredProcessingMethod)
		{ }

		public XmlVector3IntProcessor(XmlVector3IntAttributesProcessor attributesProcessor, XmlVector3IntElementsProcessor elementsProcessor, XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: base(attributesProcessor, elementsProcessor, preferredProcessingMethod)
		{ }
	}
}