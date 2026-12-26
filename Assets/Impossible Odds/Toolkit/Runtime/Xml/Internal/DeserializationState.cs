using System.Xml;
using System.Xml.Linq;

namespace ImpossibleOdds.Xml
{
	internal struct DeserializationState
	{
		private const string XmlnsNamespaceURI = "http://www.w3.org/2000/xmlns/";
		private const string XmlnsPrefix = "xmlns";

		public readonly XmlSerializationDefinition definition;
		public readonly XmlReader reader;

		public XmlNodeType NodeType => reader.NodeType;

		public string Name => reader.Name;

		public string Value => reader.Value;

		public int Depth => reader.Depth;

		public bool HasAttributes => reader.HasAttributes;

		public bool IsEmptyElement => reader.IsEmptyElement;

		/// <summary>
		/// The namespace-qualified name of the element the reader is positioned on.
		/// </summary>
		public XName ElementName => XNamespace.Get(reader.NamespaceURI) + reader.LocalName;

		/// <summary>
		/// The namespace-qualified name of the attribute the reader is positioned on, namespace declarations included.
		/// </summary>
		public XName AttributeName
		{
			get
			{
				if (reader.NamespaceURI != XmlnsNamespaceURI)
				{
					return XNamespace.Get(reader.NamespaceURI) + reader.LocalName;
				}

				// Namespace declarations: xmlns:prefix="..." or the default xmlns="...".
				return (reader.Prefix == XmlnsPrefix) ? XNamespace.Xmlns + reader.LocalName : XmlnsPrefix;
			}
		}

		public bool Read()
		{
			return reader.Read();
		}

		public bool MoveToAttribute(string attributeName)
		{
			return reader.MoveToAttribute(attributeName);
		}

		public bool MoveToNextAttribute()
		{
			return reader.MoveToNextAttribute();
		}

		public bool MoveToElement()
		{
			return reader.MoveToElement();
		}

		public string GetAttribute(string attributeName)
		{
			return reader.GetAttribute(attributeName);
		}

		public DeserializationState(XmlSerializationDefinition definition, XmlReader reader)
		{
			this.definition = definition;
			this.reader = reader;
		}
	}
}
