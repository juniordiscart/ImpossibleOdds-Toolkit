using System.Xml;
using System.Xml.Linq;
using UnityEngine;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlVector2AttributesProcessor : UnityPrimitiveXmlAttributesProcessor<Vector2>
	{
		private static readonly string[] XY = {"x", "y"};

		public override string[] Keys => XY;

		protected override XElement Serialize(Vector2 value)
		{
			XElement xmlElement = CreateElement();
			xmlElement.SetAttributeValue(XY[0], value.x);
			xmlElement.SetAttributeValue(XY[1], value.y);
			return xmlElement;
		}

		protected override Vector2 Deserialize(XElement xmlData)
		{
			return new Vector2(
				XmlConvert.ToSingle(xmlData.Attribute(XY[0]).Value),
				XmlConvert.ToSingle(xmlData.Attribute(XY[1]).Value)
			);
		}
	}

	public class XmlVector2ElementsProcessor : UnityPrimitiveXmlElementsProcessor<Vector2>
	{
		private static readonly string[] XY = {"x", "y"};

		public override string[] Keys => XY;

		protected override XElement Serialize(Vector2 value)
		{
			XElement xElement = CreateElement();
			xElement.Add(new XElement(XY[0], value.x));
			xElement.Add(new XElement(XY[1], value.y));

			return xElement;
		}

		protected override Vector2 Deserialize(XElement xmlData)
		{
			return new Vector2(
				XmlConvert.ToSingle(xmlData.Element(XY[0]).Value),
				XmlConvert.ToSingle(xmlData.Element(XY[1]).Value)
			);
		}
	}

	public class XmlVector2Processor : UnityPrimitiveXmlSwitchProcessor<XmlVector2AttributesProcessor, XmlVector2ElementsProcessor, Vector2>
	{
		public XmlVector2Processor(XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: this(new XmlVector2AttributesProcessor(), new XmlVector2ElementsProcessor(), preferredProcessingMethod)
		{ }

		public XmlVector2Processor(XmlVector2AttributesProcessor attributesProcessor, XmlVector2ElementsProcessor elementsProcessor, XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: base(attributesProcessor, elementsProcessor, preferredProcessingMethod)
		{ }
	}
}