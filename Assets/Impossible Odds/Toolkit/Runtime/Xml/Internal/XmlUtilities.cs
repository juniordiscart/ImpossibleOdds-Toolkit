using System;
using System.Collections;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Xml
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	internal static class XmlUtilities
	{
		/// <summary>
		/// The attribute that marks an element as representing a null value: xsi:nil.
		/// </summary>
		public static readonly XName NilKey = XNamespace.Get(XmlSerializationDefinition.XmlSchemaUrl) + "nil";

		/// <summary>
		/// The processors that build XML names from the names of members or entries report a name that isn't valid in XML with this toolkit's own XmlException.
		/// System.Xml reports it with an exception of its own, which the serializer would otherwise wrap in a SerializationException.
		/// </summary>
		/// <param name="e">The exception of System.Xml.</param>
		/// <returns>The exception to throw instead.</returns>
		public static XmlException InvalidName(System.Xml.XmlException e)
		{
			return new XmlException($"The data can't be represented in XML. {e.Message}", e);
		}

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
		/// Names the entries of a serialized list, and those of the lists nested inside it, after the entry names per level of nesting.
		/// The serialized list is walked alongside the list it was serialized from, so that the entries holding a list at runtime are the ones named further,
		/// whatever their declared type. A level without a name keeps the names its entries were serialized with.
		/// </summary>
		/// <param name="listElement">The serialized list.</param>
		/// <param name="list">The list it was serialized from.</param>
		/// <param name="entryNames">The names of the entries per level of nesting. A level without a name is null.</param>
		/// <param name="level">The level of nesting of the list.</param>
		internal static void NameListEntries(XElement listElement, IList list, XName[] entryNames, int level = 0)
		{
			if (level >= entryNames.Length)
			{
				return;
			}

			XName entryName = entryNames[level];
			bool hasDeeperLevels = (level + 1) < entryNames.Length;
			if ((entryName == null) && !hasDeeperLevels)
			{
				return;
			}

			// A list is serialized as a child element per entry, in order.
			int index = 0;
			foreach (XElement entry in listElement.Elements())
			{
				if (entryName != null)
				{
					entry.Name = entryName;
				}

				if (hasDeeperLevels && (index < list.Count) && (list[index] is IList nestedList))
				{
					NameListEntries(entry, nestedList, entryNames, level + 1);
				}

				++index;
			}
		}

		/// <summary>
		/// An attribute can't represent a null value, so a member written as an attribute is left out when its value is null, whatever the null value handling.
		/// A required member can't be left out, as the data would then fail its own required check when it's read.
		/// </summary>
		/// <param name="sourceType">The type that defines the member.</param>
		/// <param name="member">The member with a null value.</param>
		/// <param name="requiredValueFeature">The required value feature, which may be null.</param>
		internal static void ThrowIfRequiredAttributeIsNull(Type sourceType, ISerializableMember member, IRequiredValueFeature requiredValueFeature)
		{
			if ((requiredValueFeature != null) && requiredValueFeature.IsMemberRequired(sourceType, member))
			{
				throw new XmlException($"The member '{member.Member.Name}' of type {member.Member.DeclaringType?.Name} is marked as required and is written as an XML attribute, which can't represent its null value.");
			}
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
