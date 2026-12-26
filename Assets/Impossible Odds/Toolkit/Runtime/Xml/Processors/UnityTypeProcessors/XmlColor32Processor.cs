using System.Xml;
using System.Xml.Linq;
using UnityEngine;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlColor32AttributesProcessor : UnityPrimitiveXmlAttributesProcessor<Color32>
	{
		private static readonly string[] RGBA = {"r", "g", "b", "a"};

		public override string[] Keys => RGBA;

		protected override XElement Serialize(Color32 value)
		{
			XElement xmlElement = CreateElement();
			xmlElement.SetAttributeValue(RGBA[0], value.r);
			xmlElement.SetAttributeValue(RGBA[1], value.g);
			xmlElement.SetAttributeValue(RGBA[2], value.b);
			xmlElement.SetAttributeValue(RGBA[3], value.a);
			return xmlElement;
		}

		protected override Color32 Deserialize(XElement xmlData)
		{
			return new Color32(
				XmlConvert.ToByte(xmlData.Attribute(RGBA[0]).Value),
				XmlConvert.ToByte(xmlData.Attribute(RGBA[1]).Value),
				XmlConvert.ToByte(xmlData.Attribute(RGBA[2]).Value),
				XmlConvert.ToByte(xmlData.Attribute(RGBA[3]).Value)
			);
		}
	}

	public class XmlColor32ElementsProcessor : UnityPrimitiveXmlElementsProcessor<Color32>
	{
		private static readonly string[] RGBA = {"r", "g", "b", "a"};
		

		public override string[] Keys => RGBA;

		protected override XElement Serialize(Color32 value)
		{
			XElement xElement = CreateElement();
			xElement.Add(new XElement(RGBA[0], value.r));
			xElement.Add(new XElement(RGBA[1], value.g));
			xElement.Add(new XElement(RGBA[2], value.b));
			xElement.Add(new XElement(RGBA[3], value.a));

			return xElement;
		}

		protected override Color32 Deserialize(XElement xmlData)
		{
			return new Color32(
				XmlConvert.ToByte(xmlData.Element(RGBA[0]).Value),
				XmlConvert.ToByte(xmlData.Element(RGBA[1]).Value),
				XmlConvert.ToByte(xmlData.Element(RGBA[2]).Value),
				XmlConvert.ToByte(xmlData.Element(RGBA[3]).Value)
			);
		}
	}

	public class XmlColor32Processor : UnityPrimitiveXmlSwitchProcessor<XmlColor32AttributesProcessor, XmlColor32ElementsProcessor, Color32>
	{
		public XmlColor32Processor(XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: this(new XmlColor32AttributesProcessor(), new XmlColor32ElementsProcessor(), preferredProcessingMethod)
		{ }

		public XmlColor32Processor(XmlColor32AttributesProcessor attributesProcessor, XmlColor32ElementsProcessor elementsProcessor, XmlPrimitiveProcessingMethod preferredProcessingMethod)
		: base(attributesProcessor, elementsProcessor, preferredProcessingMethod)
		{ }
	}
}