using System;
using System.Collections;
using System.Reflection;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	/// <summary>
	/// A (de)serialization processor for custom list types: classes or structs that implement IList and are marked with XmlList.
	/// The entries of the list are processed by the sequence processor, and are named after the list's entry name.
	/// Members marked with XmlAttribute are written as attributes of the list element. Other member attributes are not supported.
	/// </summary>
	public class XmlCustomSequenceProcessor : AbstractCustomObjectProcessor, IDeserializationToTargetProcessor
	{
		public bool SupportsRequiredValues => RequiredValueFeature != null;

		public IRequiredValueFeature RequiredValueFeature { get; set; }

		public IXmlTypeResolutionFeature TypeResolutionFeature { get; }

		/// <summary>
		/// The processor that (de)serializes the entries of the list.
		/// </summary>
		public XmlSequenceProcessor SequenceProcessor { get; }

		public XmlCustomSequenceProcessor(IXmlTypeResolutionFeature typeResolutionFeature, XmlSequenceProcessor sequenceProcessor)
		{
			typeResolutionFeature.ThrowIfNull(nameof(typeResolutionFeature));
			sequenceProcessor.ThrowIfNull(nameof(sequenceProcessor));

			TypeResolutionFeature = typeResolutionFeature;
			SequenceProcessor = sequenceProcessor;
		}

		/// <inheritdoc />
		public override bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			try
			{
				if (!CanSerialize(objectToSerialize, context.Definition))
				{
					result = null;
					return false;
				}

				result = Serialize(objectToSerialize, context);
				return true;
			}
			catch (System.Xml.XmlException e)
			{
				throw XmlUtilities.InvalidName(e);
			}
		}

		/// <inheritdoc />
		public override bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			try
			{
				// The instance type is resolved once, both to check whether this processor accepts the data and to create the instance.
				if (!TryResolveInstanceType(targetType, dataToDeserialize, context, out Type instanceType))
				{
					result = null;
					return false;
				}

				// Without data, the nullable target type resolves to null.
				if (dataToDeserialize == null)
				{
					result = null;
					return true;
				}

				object targetInstance = CreateInstance(instanceType);
				DeserializeInto(targetInstance, (XElement)dataToDeserialize, context);
				result = targetInstance;
				return true;
			}
			catch (System.Xml.XmlException e)
			{
				throw XmlUtilities.InvalidName(e);
			}
		}

		/// <inheritdoc />
		public bool TryDeserialize(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			try
			{
				if ((deserializationTarget == null) || !TryResolveInstanceType(deserializationTarget.GetType(), dataToDeserialize, context, out _))
				{
					return false;
				}

				// If the source value is null, then there is little to do.
				if (dataToDeserialize != null)
				{
					DeserializeInto(deserializationTarget, (XElement)dataToDeserialize, context);
				}

				return true;
			}
			catch (System.Xml.XmlException e)
			{
				throw XmlUtilities.InvalidName(e);
			}
		}

		/// <inheritdoc />
		public override bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return
				(definition is IXmlSerializationDefinition) &&
				((objectToSerialize == null) || IsCustomList(objectToSerialize.GetType()));
		}

		/// <inheritdoc />
		public override bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return TryResolveInstanceType(targetType, dataToDeserialize, new SerializationContext(definition), out _);
		}

		/// <summary>
		/// Does this processor accept the data to apply onto the existing target?
		/// </summary>
		public bool CanDeserialize(object deserializationTarget, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// Not through CanDeserialize(Type, object, ISerializationDefinition): from within this class, that call would resolve to this overload instead of the overridden one, and recurse endlessly.
			return (deserializationTarget != null) && TryResolveInstanceType(deserializationTarget.GetType(), dataToDeserialize, new SerializationContext(definition), out _);
		}

		/// <summary>
		/// Serialize the object, which this processor accepts.
		/// </summary>
		protected virtual object Serialize(object objectToSerialize, in SerializationContext context)
		{
			if (objectToSerialize == null)
			{
				return null;
			}

			Type sourceType = objectToSerialize.GetType();
			ThrowIfTypeInformationInElements(sourceType);

			XElement element = new XElement("ListElement"); // At this stage, we don't know the name yet.
			InvokeOnSerializationCallback(objectToSerialize, element);
			SequenceProcessor.SerializeEntriesInto((IList)objectToSerialize, element, context);

			string entryName = GetEntryName(sourceType);
			foreach (XElement entry in element.Elements())
			{
				entry.Name = entryName;
			}

			SerializeMembers(objectToSerialize, element, context);
			TypeResolutionFeature.InsertTypeInData(sourceType, element, GetXmlDefinition(context), context);
			InvokeOnSerializedCallback(objectToSerialize, element);
			return element;
		}

		/// <summary>
		/// Apply the data onto the existing target, which this processor accepts.
		/// </summary>
		protected virtual void DeserializeInto(object deserializationTarget, XElement source, in SerializationContext context)
		{
			InvokeOnDeserializationCallback(deserializationTarget, source);
			DeserializeMembers(deserializationTarget, source, context);

			if (!SequenceProcessor.TryDeserialize(deserializationTarget, source, context))
			{
				throw new XmlException($"The {nameof(XmlSequenceProcessor)} failed to deserialize the entries of the list of type {deserializationTarget.GetType().Name}.");
			}

			InvokeOnDeserializedCallback(deserializationTarget, source);
		}

		/// <summary>
		/// Finds the type of the instance to create for the data, and checks whether this processor accepts it.
		/// </summary>
		private bool TryResolveInstanceType(Type targetType, object dataToDeserialize, in SerializationContext context, out Type instanceType)
		{
			targetType.ThrowIfNull(nameof(targetType));

			if (context.Definition is not IXmlSerializationDefinition xmlDefinition)
			{
				instanceType = null;
				return false;
			}

			switch (dataToDeserialize)
			{
				case null:
					instanceType = targetType;
					return IsCustomList(targetType) && SerializationUtilities.IsNullableType(targetType);
				case XElement xElement when IsCustomList(targetType):
					instanceType = TypeResolutionFeature.FindTypeInSourceData(targetType, xElement, xmlDefinition, context);
					return IsCustomList(instanceType);
				default:
					instanceType = null;
					return false;
			}
		}

		private void SerializeMembers(object source, XElement element, in SerializationContext context)
		{
			ISerializableMember[] members = SerializationUtilities.GetTypeMap(source.GetType()).GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute));
			ISerializationDefinition attributeDefinition = GetXmlDefinition(context).AttributeSerializationDefinition;

			foreach (ISerializableMember member in members)
			{
				if (member.Attribute is not XmlAttributeAttribute attributeAttribute)
				{
					throw new XmlException($"Member {member.Member.Name} of the list of type {source.GetType().Name} is marked with {member.Attribute.GetType().Name}, but only {nameof(XmlAttributeAttribute)} is supported on types marked with {nameof(XmlListAttribute)}.");
				}

				object value = member.GetValue(source);
				if (value == null)
				{
					XmlUtilities.ThrowIfRequiredAttributeIsNull(source.GetType(), member, RequiredValueFeature);
					continue;
				}

				element.SetAttributeValue(GetKey(attributeAttribute, member.Member), Serializer.Serialize(value, context.WithDefinition(attributeDefinition)));
			}
		}

		private void DeserializeMembers(object target, XElement source, in SerializationContext context)
		{
			Type targetType = target.GetType();
			ISerializationReflectionMap typeMap = SerializationUtilities.GetTypeMap(targetType);
			ISerializableMember[] members = typeMap.GetSerializableMembers(typeof(AbstractXmlMemberAttribute));
			ISerializationDefinition attributeDefinition = GetXmlDefinition(context).AttributeSerializationDefinition;

			foreach (ISerializableMember member in members)
			{
				if (member.Attribute is not XmlAttributeAttribute attributeAttribute)
				{
					throw new XmlException($"Member {member.Member.Name} of the list of type {targetType.Name} is marked with {member.Attribute.GetType().Name}, but only {nameof(XmlAttributeAttribute)} is supported on types marked with {nameof(XmlListAttribute)}.");
				}

				XAttribute attribute = source.Attribute(GetKey(attributeAttribute, member.Member));
				if (attribute == null)
				{
					// Missing members are left untouched, unless they are required.
					if (SupportsRequiredValues && RequiredValueFeature.IsMemberRequired(targetType, member))
					{
						throw new SerializationException($"The member '{member.Member.Name}' is marked as required on type {member.Member.DeclaringType?.Name} but is not present in the source.");
					}

					continue;
				}

				object result = Serializer.Deserialize(member.MemberType, attribute.Value, context.WithDefinition(attributeDefinition));
				if ((result == null) && SupportsRequiredValues && !RequiredValueFeature.IsValueValid(targetType, member, null))
				{
					throw new SerializationException($"The member '{member.Member.Name}' is marked as required on type {member.Member.DeclaringType?.Name} but the value is null in the source.");
				}

				if ((result == null) && !SerializationUtilities.IsNullableType(member.MemberType))
				{
					throw new SerializationException(GetNullNotAllowedMessage(member));
				}

				member.SetValue(target, result);
			}
		}

		/// <summary>
		/// The entries of a custom list are its child elements, so type information can only be stored in attributes.
		/// </summary>
		private static void ThrowIfTypeInformationInElements(Type sourceType)
		{
			foreach (ITypeResolutionParameter parameter in SerializationUtilities.GetTypeMap(sourceType).GetTypeResolutionParameters(typeof(XmlTypeAttribute)))
			{
				XmlTypeAttribute xmlTypeAttribute = XmlUtilities.GetXmlTypeAttribute(parameter);
				if ((xmlTypeAttribute != null) && xmlTypeAttribute.SetAsElement && parameter.Target.IsAssignableFrom(sourceType))
				{
					throw new XmlException($"The type information for the list of type {sourceType.Name} is set to be stored as an element, but lists marked with {nameof(XmlListAttribute)} only support type information stored as an attribute.");
				}
			}
		}

		/// <summary>
		/// Lists need their constructor to run, as it sets up their storage.
		/// So unlike custom objects, they are created with their parameterless constructor, when they have one.
		/// </summary>
		private static object CreateInstance(Type instanceType)
		{
			bool hasParameterlessConstructor =
				instanceType.IsValueType ||
				(instanceType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) != null);

			return hasParameterlessConstructor ?
				Activator.CreateInstance(instanceType, true) :
				SerializationUtilities.CreateInstance(instanceType);
		}

		private static bool IsCustomList(Type type)
		{
			return typeof(IList).IsAssignableFrom(type) && SerializationUtilities.GetTypeMap(type).IsMarkedWith(typeof(XmlListAttribute));
		}

		private static string GetEntryName(Type type)
		{
			XmlListAttribute listAttribute = (XmlListAttribute)Attribute.GetCustomAttribute(type, typeof(XmlListAttribute), true);
			return !string.IsNullOrWhiteSpace(listAttribute?.EntryName) ? listAttribute.EntryName : XmlListAttribute.DefaultListEntryName;
		}

		private static string GetKey(AbstractXmlMemberAttribute xmlAttribute, MemberInfo member)
		{
			return !string.IsNullOrWhiteSpace(xmlAttribute.Key) ? xmlAttribute.Key : member.Name;
		}

		/// <summary>
		/// The XML definition of the context, which holds the definition for attributes.
		/// </summary>
		private static IXmlSerializationDefinition GetXmlDefinition(in SerializationContext context)
		{
			if (context.Definition is IXmlSerializationDefinition xmlDefinition)
			{
				return xmlDefinition;
			}

			throw new XmlException($"The {nameof(XmlCustomSequenceProcessor)} requires a serialization definition that implements {nameof(IXmlSerializationDefinition)}, but got one of type {context.Definition?.GetType().Name ?? "null"}.");
		}
	}
}
