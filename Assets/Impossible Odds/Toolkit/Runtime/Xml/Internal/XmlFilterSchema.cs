using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Xml
{
	/// <summary>
	/// Describes which parts of an XML element can be consumed when deserializing it into a given type,
	/// so that everything else can be skipped while reading the XML data.
	/// </summary>
	internal sealed class XmlFilterSchema
	{
		public enum FilterKind
		{
			/// <summary>
			/// The element is read in full, e.g. primitive values, enums, Unity types.
			/// </summary>
			ReadAll,
			/// <summary>
			/// Only the attributes and child elements mapped by the custom object's members are kept.
			/// </summary>
			CustomObject,
			/// <summary>
			/// Each child element is an entry of a list.
			/// </summary>
			Sequence,
			/// <summary>
			/// Each child element is an entry of a dictionary, keyed by its name.
			/// </summary>
			Lookup
		}

		private static readonly ConcurrentDictionary<(Type, XName), XmlFilterSchema> SchemaCache = new ConcurrentDictionary<(Type, XName), XmlFilterSchema>();

		private readonly Dictionary<XName, ChildElementInfo> childElements = new Dictionary<XName, ChildElementInfo>();
		private readonly HashSet<XName> attributeNames = new HashSet<XName>();
		private readonly Type entryType;

		public FilterKind Kind { get; }

		static XmlFilterSchema()
		{
			// The schemas are derived from the type maps, so they become stale when those are cleared.
			SerializationUtilities.CachesCleared += SchemaCache.Clear;
		}

		/// <summary>
		/// Get the filter schema for deserializing an element into the target type.
		/// </summary>
		/// <param name="targetType">The type the element will be deserialized into.</param>
		/// <param name="typeResolutionKey">The default key under which type information is stored in the XML data.</param>
		/// <returns>The filter schema for the target type.</returns>
		public static XmlFilterSchema Get(Type targetType, XName typeResolutionKey)
		{
			targetType.ThrowIfNull(nameof(targetType));
			typeResolutionKey.ThrowIfNull(nameof(typeResolutionKey));

			return SchemaCache.GetOrAdd((targetType, typeResolutionKey), key => new XmlFilterSchema(key.Item1, key.Item2));
		}

		private XmlFilterSchema(Type targetType, XName typeResolutionKey)
		{
			// Match the order in which the XML serialization definition considers its processors.
			if (typeof(IDictionary).IsAssignableFrom(targetType))
			{
				Kind = FilterKind.Lookup;
				entryType = new DictionaryCollectionTypeInfo(targetType).valueType;
			}
			else if (typeof(IList).IsAssignableFrom(targetType))
			{
				Kind = FilterKind.Sequence;
				entryType = targetType.IsArray ? targetType.GetElementType() : new ListCollectionTypeInfo(targetType).elementType;
			}
			else if (TryBuildCustomObjectSchema(targetType, typeResolutionKey))
			{
				Kind = FilterKind.CustomObject;
			}
			else
			{
				Kind = FilterKind.ReadAll;
			}
		}

		/// <summary>
		/// Check whether the attribute should be kept for deserialization.
		/// </summary>
		/// <param name="attributeName">Name of the attribute.</param>
		/// <returns>True if the attribute should be kept.</returns>
		public bool IsAttributeSupported(XName attributeName)
		{
			// Any element may represent a null value, so the nil marker is always kept.
			if (attributeName == XmlUtilities.NilKey)
			{
				return true;
			}

			return Kind switch
			{
				FilterKind.ReadAll => true,
				FilterKind.CustomObject => attributeNames.Contains(attributeName),
				_ => false  // Lists and dictionaries only consume their child elements.
			};
		}

		/// <summary>
		/// Check whether the child element should be kept for deserialization, and if so, as what type it should be filtered further.
		/// </summary>
		/// <param name="elementName">Name of the child element.</param>
		/// <param name="entryName">For lists: the name each entry must have, or null when any name is accepted.</param>
		/// <param name="childType">The type to further filter the child element as, or null when it should be read in full.</param>
		/// <param name="childEntryName">The entry name constraint for the child element's own entries, if it is a list.</param>
		/// <returns>True if the child element should be kept.</returns>
		public bool TryGetChildType(XName elementName, XName entryName, out Type childType, out XName childEntryName)
		{
			childEntryName = null;

			switch (Kind)
			{
				case FilterKind.Sequence:
					childType = entryType;
					return (entryName == null) || (elementName == entryName);
				case FilterKind.Lookup:
					childType = entryType;
					return true;
				case FilterKind.CustomObject:
					if (childElements.TryGetValue(elementName, out ChildElementInfo childInfo))
					{
						childType = childInfo.type;
						childEntryName = childInfo.entryName;
						return true;
					}

					childType = null;
					return false;
				default:
					childType = null;
					return true;
			}
		}

		private bool TryBuildCustomObjectSchema(Type targetType, XName typeResolutionKey)
		{
			ITypeResolutionParameter[] typeResolutionParameters = SerializationUtilities.GetTypeMap(targetType).GetTypeResolutionParameters(typeof(XmlTypeAttribute));

			// The actual type may be a sub-type, which is only known once its type information has been read.
			// So the members of every type the data could resolve to are taken into account.
			List<Type> candidateTypes = new List<Type>() { targetType };
			foreach (ITypeResolutionParameter typeResolutionParameter in typeResolutionParameters)
			{
				if (targetType.IsAssignableFrom(typeResolutionParameter.Target) && !candidateTypes.Contains(typeResolutionParameter.Target))
				{
					candidateTypes.Add(typeResolutionParameter.Target);
				}
			}

			if (!candidateTypes.Exists(candidateType => Attribute.IsDefined(candidateType, typeof(XmlObjectAttribute), true)))
			{
				return false;
			}

			foreach (Type candidateType in candidateTypes)
			{
				foreach (ISerializableMember member in SerializationUtilities.GetTypeMap(candidateType).GetSerializableMembers(typeof(AbstractXmlMemberAttribute)))
				{
					AbstractXmlMemberAttribute memberAttribute = (AbstractXmlMemberAttribute)member.Attribute;
					XName key = !string.IsNullOrWhiteSpace(memberAttribute.Key) ? memberAttribute.Key : member.Member.Name;

					switch (memberAttribute)
					{
						case XmlAttributeAttribute:
							attributeNames.Add(key);
							break;
						case XmlCDataAttribute:
							AddChildElement(key, null, null);
							break;
						case XmlListElementAttribute listElementAttribute:
							AddChildElement(key, member.MemberType, !string.IsNullOrEmpty(listElementAttribute.EntryName) ? listElementAttribute.EntryName : null);
							break;
						default:
							AddChildElement(key, member.MemberType, null);
							break;
					}
				}
			}

			// Keep the type information, wherever it is stored.
			foreach (ITypeResolutionParameter typeResolutionParameter in typeResolutionParameters)
			{
				XmlTypeAttribute xmlTypeAttribute = XmlUtilities.GetXmlTypeAttribute(typeResolutionParameter);

				if (xmlTypeAttribute == null)
				{
					continue;
				}

				XName key = !string.IsNullOrEmpty(xmlTypeAttribute.KeyOverride) ? xmlTypeAttribute.KeyOverride : typeResolutionKey;
				if (xmlTypeAttribute.SetAsElement)
				{
					AddChildElement(key, null, null);
				}
				else
				{
					attributeNames.Add(key);
				}
			}

			return true;
		}

		private void AddChildElement(XName key, Type childType, XName entryName)
		{
			ChildElementInfo childInfo = new ChildElementInfo(childType, entryName);

			// When different candidate types map the same key differently, the element can't be filtered further reliably.
			if (childElements.TryGetValue(key, out ChildElementInfo existingInfo) && !existingInfo.Equals(childInfo))
			{
				childElements[key] = new ChildElementInfo(null, null);
			}
			else
			{
				childElements[key] = childInfo;
			}
		}

		private readonly struct ChildElementInfo : IEquatable<ChildElementInfo>
		{
			public readonly Type type;
			public readonly XName entryName;

			public ChildElementInfo(Type type, XName entryName)
			{
				this.type = type;
				this.entryName = entryName;
			}

			public bool Equals(ChildElementInfo other)
			{
				return (type == other.type) && (entryName == other.entryName);
			}

			public override bool Equals(object obj)
			{
				return (obj is ChildElementInfo other) && Equals(other);
			}

			public override int GetHashCode()
			{
				return HashCode.Combine(type, entryName);
			}
		}
	}
}
