using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Xml
{
	internal static class XmlUtilities
	{
		/// <summary>
		/// The attribute that marks an element as representing a null value: xsi:nil.
		/// </summary>
		public static readonly XName NilKey = XNamespace.Get(XmlSerializationDefinition.XmlSchemaURL) + "nil";

		/// <summary>
		/// Create an element that represents a null value, marked with xsi:nil="true".
		/// An empty element can't be used for this, as it also represents empty values, e.g. empty strings and lists.
		/// </summary>
		/// <param name="name">Name of the element.</param>
		/// <returns>The element representing a null value.</returns>
		public static XElement CreateNilElement(XName name)
		{
			return new XElement(name, new XAttribute(NilKey, "true"));
		}

		/// <summary>
		/// Check whether the element represents a null value, i.e. it is marked with xsi:nil set to "true" or "1".
		/// </summary>
		/// <param name="element">The element to check.</param>
		/// <returns>True if the element represents a null value.</returns>
		public static bool IsNil(XElement element)
		{
			element.ThrowIfNull(nameof(element));

			XAttribute nilAttribute = element.Attribute(NilKey);
			if (nilAttribute == null)
			{
				return false;
			}

			string value = nilAttribute.Value.Trim();
			return (value == "true") || (value == "1");
		}

		/// <summary>
		/// Get the XML type attribute behind a type resolution parameter. The parameter wraps the attribute when it was declared on a sub-type, referring back to its base type.
		/// </summary>
		/// <param name="parameter">The type resolution parameter.</param>
		/// <returns>The XML type attribute, or null if the parameter is not based on one.</returns>
		public static XmlTypeAttribute GetXmlTypeAttribute(ITypeResolutionParameter parameter)
		{
			return parameter switch
			{
				XmlTypeAttribute xmlTypeAttribute => xmlTypeAttribute,
				IInvertedTypeResolutionParameter inverted => inverted.OriginalParameter as XmlTypeAttribute,
				_ => null
			};
		}

		/// <summary>
		/// Counts the child elements of the element, without allocating an iterator or array to do so.
		/// </summary>
		/// <param name="element">The element to count the child elements of.</param>
		/// <returns>The number of child elements.</returns>
		public static int CountElements(XElement element)
		{
			element.ThrowIfNull(nameof(element));

			int count = 0;
			for (XNode node = element.FirstNode; node != null; node = node.NextNode)
			{
				if (node is XElement)
				{
					++count;
				}
			}

			return count;
		}

		/// <summary>
		/// Pick what to hand to the deserialization processors for an XML element: the element itself when it carries structure,
		/// or just its text value when it is a plain value element.
		/// </summary>
		/// <param name="element">The element to deserialize.</param>
		/// <param name="targetType">The type the element will be deserialized into.</param>
		/// <returns>Either the element itself, or its text value.</returns>
		public static object GetDeserializableValue(XElement element, Type targetType)
		{
			element.ThrowIfNull(nameof(element));
			targetType.ThrowIfNull(nameof(targetType));

			// An element marked as nil represents a null value, whatever its type.
			if (IsNil(element))
			{
				return null;
			}

			// Child elements or attributes mean the element itself is the data, e.g. a custom object or a Unity primitive.
			if (element.HasElements || element.HasAttributes)
			{
				return element;
			}

			// An element without any content, e.g. <element />, is kept as-is, so that objects and collections
			// can still be created as empty instances. Strings take its (empty) value instead.
			if ((element.FirstNode == null) && (targetType != typeof(string)))
			{
				return element;
			}

			return element.Value;
		}
	}
}
