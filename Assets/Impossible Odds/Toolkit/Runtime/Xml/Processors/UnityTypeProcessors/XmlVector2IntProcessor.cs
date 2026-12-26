using System.Xml;
using System.Xml.Linq;
using UnityEngine;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlVector2IntAttributesProcessor : UnityPrimitiveXmlAttributesProcessor<Vector2Int>
	{
		private static readonly string[] XY = {"x", "y"};

		public override string[] Keys => XY;

		protected override XElement Serialize(Vector2Int value)
		{
			XElement xmlElement = CreateElement();
			xmlElement.SetAttributeValue(XY[0], value.x);
			xmlElement.SetAttributeValue(XY[1], value.y);
			return xmlElement;
		}

		protected override Vector2Int Deserialize(XElement xmlData)
		{
			return new Vector2Int(
				XmlConvert.ToInt32(xmlData.Attribute(XY[0]).Value),
				XmlConvert.ToInt32(xmlData.Attribute(XY[1]).Value)
			);
		}
	}

	public class XmlVector2IntElementsProcessor : UnityPrimitiveXmlElementsProcessor<Vector2Int>
	{
		private static readonly string[] XY = {"x", "y"};

		public override string[] Keys => XY;

		protected override XElement Serialize(Vector2Int value)
		{
			XElement xElement = CreateElement();
			xElement.Add(new XElement(XY[0], value.x));
			xElement.Add(new XElement(XY[1], value.y));

			return xElement;
		}

		protected override Vector2Int Deserialize(XElement xmlData)
		{
			return new Vector2Int(
				XmlConvert.ToInt32(xmlData.Element(XY[0]).Value),
				XmlConvert.ToInt32(xmlData.Element(XY[1]).Value)
			);
		}
	}

	public class XmlVector2IntProcessor : UnityPrimitiveXmlSwitchProcessor<XmlVector2IntAttributesProcessor, XmlVector2IntElementsProcessor, Vector2Int>
	{
		public XmlVector2IntProcessor(XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: this(new XmlVector2IntAttributesProcessor(), new XmlVector2IntElementsProcessor(), preferredProcessingMethod)
		{ }

		public XmlVector2IntProcessor(XmlVector2IntAttributesProcessor attributesProcessor, XmlVector2IntElementsProcessor elementsProcessor, XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: base(attributesProcessor, elementsProcessor, preferredProcessingMethod)
		{ }
	}
}