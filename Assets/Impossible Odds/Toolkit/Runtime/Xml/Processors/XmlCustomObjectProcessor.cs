using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
#if UNITY_6000_5_OR_NEWER
    // Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class XmlCustomObjectProcessor : AbstractCustomObjectProcessor, IDeserializationToTargetProcessor
    {
        /// <summary>
        /// Returned for members that are not present in the source data, and should be left untouched.
        /// </summary>
        private static readonly object NotPresent = new object();

        public bool ParallelProcessingEnabled => ParallelProcessingFeature is { Enabled: true };
        public bool SupportsRequiredValues => RequiredValueFeature != null;
        public IParallelProcessingFeature ParallelProcessingFeature { get; set; }
        public IRequiredValueFeature RequiredValueFeature { get; set; }

        /// <summary>
        /// Decides whether members with a null value are written as a nil element or left out. Without it, null values are written.
        /// Members written as an XML attribute are always left out, as an attribute can't represent a null value.
        /// </summary>
        public INullValueHandlingFeature NullValueHandlingFeature { get; set; }

        public IXmlTypeResolutionFeature TypeResolutionFeature { get; }

        public XmlCustomObjectProcessor(IXmlTypeResolutionFeature typeResolutionFeature)
        {
            typeResolutionFeature.ThrowIfNull(nameof(typeResolutionFeature));
            TypeResolutionFeature = typeResolutionFeature;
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

                object targetInstance = SerializationUtilities.CreateInstance(instanceType);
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
                // Resolved with the context of the call, rather than through the hook, which starts from a context of its own.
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
                ((objectToSerialize == null) || SerializationUtilities.GetTypeMap(objectToSerialize.GetType()).IsMarkedWith(typeof(XmlObjectAttribute)));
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

            XElement element = new XElement("Element"); // At this stage, we don't know the name yet.

            InvokeOnSerializationCallback(objectToSerialize, element);
            object serializedResult = SerializeMembers(objectToSerialize, element, context);
            InvokeOnSerializedCallback(objectToSerialize, element);
            return serializedResult;
        }

        /// <summary>
        /// Apply the data onto the existing target, which this processor accepts.
        /// </summary>
        protected virtual void DeserializeInto(object deserializationTarget, XElement source, in SerializationContext context)
        {
            InvokeOnDeserializationCallback(deserializationTarget, source);
            DeserializeMembers(deserializationTarget, source, context);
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
                    return SerializationUtilities.IsNullableType(targetType);
                case XElement xElement:
                    instanceType = TypeResolutionFeature.FindTypeInSourceData(targetType, xElement, xmlDefinition, context);
                    return SerializationUtilities.GetTypeMap(instanceType).IsMarkedWith(typeof(XmlObjectAttribute));
                default:
                    instanceType = null;
                    return false;
            }
        }

        private XElement SerializeMembers(object source, XElement element, in SerializationContext context)
        {
            Type sourceType = source.GetType();
            ISerializationReflectionMap sourceTypeCache = SerializationUtilities.GetTypeMap(sourceType);
            ISerializableMember[] elementFields = sourceTypeCache.GetUniqueSerializableMembers(typeof(AbstractXmlMemberAttribute));

            if (ParallelProcessingFeature.ShouldProcessInParallel(context, elementFields.Length))
            {
                element.Add(SerializeInParallel(source, elementFields, context));
            }
            else
            {
                foreach (ISerializableMember sourceMember in elementFields)
                {
                    element.Add(SerializeMember(source, sourceMember, context));
                }
            }

            // Include type information, if available.
            TypeResolutionFeature.InsertTypeInData(sourceType, element, GetXmlDefinition(context), context);
            return element;
        }

        /// <summary>
        /// Each member writes to its own slot, so that no locking is needed and the order of the members is kept.
        /// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
        /// </summary>
        private XObject[] SerializeInParallel(object source, ISerializableMember[] elementFields, in SerializationContext context)
        {
            XObject[] results = new XObject[elementFields.Length];
            ParallelProcessingFeature.ProcessIndices(context, results.Length, (index, workerContext) => results[index] = SerializeMember(source, elementFields[index], workerContext));
            return results;
        }

        private XObject SerializeMember(object source, ISerializableMember sourceMember, in SerializationContext context)
        {
            object value = sourceMember.GetValue(source);
            if (value == null)
            {
                return SerializeNullMember(source.GetType(), sourceMember);
            }

            return sourceMember.Attribute switch
            {
                XmlAttributeAttribute attributeAttribute => SerializeValue(value, sourceMember.Member, attributeAttribute, context),
                XmlElementAttribute elementAttribute => SerializeValue(value, sourceMember.Member, elementAttribute, context),
                XmlListElementAttribute listElementAttribute => SerializeValue(value, sourceMember.Member, listElementAttribute, context),
                XmlCDataAttribute cdataElementAttribute => SerializeValue(value, sourceMember.Member, cdataElementAttribute, context),
                _ => throw new XmlException($"Unsupported XML serialization attribute of type {sourceMember.Attribute.GetType().Name}.")
            };
        }

        /// <summary>
        /// A member with a null value is written as a nil element, so that it can be told apart from an empty value, or left out, as the null value handling decides.
        /// </summary>
        private XElement SerializeNullMember(Type sourceType, ISerializableMember sourceMember)
        {
            if (sourceMember.Attribute is XmlAttributeAttribute)
            {
                XmlUtilities.ThrowIfRequiredAttributeIsNull(sourceType, sourceMember, RequiredValueFeature);
                return null;
            }

            return
                ShouldWriteNullMember(sourceType, sourceMember, RequiredValueFeature, NullValueHandlingFeature) ?
                    XmlUtilities.CreateNilElement(GetElementKey((AbstractXmlMemberAttribute)sourceMember.Attribute, sourceMember.Member)) :
                    null;
        }

        private XElement SerializeValue(object fieldValue, MemberInfo memberInfo, XmlElementAttribute elementAttribute, in SerializationContext context)
        {
            fieldValue = Serializer.Serialize(fieldValue, context);

            // A value that is serialized to null is marked as such, so that it can be told apart from an empty value.
            if (fieldValue == null)
            {
                return XmlUtilities.CreateNilElement(GetElementKey(elementAttribute, memberInfo));
            }

            if (fieldValue is not XElement xmlElement)
            {
                return new XElement(GetElementKey(elementAttribute, memberInfo), fieldValue);
            }

            xmlElement.Name = GetElementKey(elementAttribute, memberInfo);
            return xmlElement;
        }

        private XAttribute SerializeValue(object fieldValue, MemberInfo memberInfo, XmlAttributeAttribute attributeAttribute, in SerializationContext context)
        {
            return new XAttribute(GetElementKey(attributeAttribute, memberInfo), Serializer.Serialize(fieldValue, context.WithDefinition(GetXmlDefinition(context).AttributeSerializationDefinition)));
        }

        private XElement SerializeValue(object fieldValue, MemberInfo memberInfo, XmlListElementAttribute listElementAttribute, in SerializationContext context)
        {
            if (fieldValue is not IList list)
            {
                throw new XmlException($"The value of member {memberInfo.Name} of type {memberInfo.DeclaringType?.Name} is requested to be serialized as a list, but does not implement the {nameof(IList)} interface.");
            }

            // If the serialized field is not an XML element, then we can't continue.
            if (!(Serializer.Serialize(list, context) is XElement xmlElement))
            {
                throw new XmlException($"The serialized result of member {memberInfo.Name} of type {memberInfo.DeclaringType?.Name} did not return a valid {nameof(XElement)} result.");
            }

            xmlElement.Name = GetElementKey(listElementAttribute, memberInfo);
            XmlUtilities.NameListEntries(xmlElement, list, listElementAttribute.EntryNamePath);
            return xmlElement;
        }

        private XElement SerializeValue(object fieldValue, MemberInfo memberInfo, XmlCDataAttribute cdataAttribute, in SerializationContext context)
        {
            XElement cdataParent = new XElement(GetElementKey(cdataAttribute, memberInfo));

            if (fieldValue != null)
            {
                cdataParent.Add(new XCData((string)Serializer.Serialize(fieldValue, context.WithDefinition(GetXmlDefinition(context).CDataSerializationDefinition))));
            }

            return cdataParent;
        }

        private void DeserializeMembers(object target, XElement source, in SerializationContext context)
        {
            // Even without any child elements or attributes, the members are still processed, so that missing required members are reported.
            Type targetType = target.GetType();
            ISerializationReflectionMap typeMap = SerializationUtilities.GetTypeMap(targetType);
            ISerializableMember[] members = typeMap.GetSerializableMembers(typeof(AbstractXmlMemberAttribute));

            if (ParallelProcessingFeature.ShouldProcessInParallel(context, members.Length))
            {
                DeserializeInParallel(target, members, source, typeMap, context);
            }
            else
            {
                foreach (ISerializableMember member in members)
                {
                    object result = DeserializeMember(source, member, typeMap, context);
                    if (result != NotPresent)
                    {
                        member.SetValue(target, result);
                    }
                }
            }
        }

        /// <summary>
        /// Processes the members into slots first, and assigns them afterwards, so that no locking is needed.
        /// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
        /// </summary>
        private void DeserializeInParallel(object target, ISerializableMember[] members, XElement source, ISerializationReflectionMap typeMap, in SerializationContext context)
        {
            object[] results = new object[members.Length];
            ParallelProcessingFeature.ProcessIndices(context, results.Length, (index, workerContext) => results[index] = DeserializeMember(source, members[index], typeMap, workerContext));

            for (int index = 0; index < members.Length; index++)
            {
                if (results[index] != NotPresent)
                {
                    members[index].SetValue(target, results[index]);
                }
            }
        }

        private object DeserializeMember(XElement source, ISerializableMember targetMember, ISerializationReflectionMap typeMap, in SerializationContext context)
        {
            object result = targetMember.Attribute switch
            {
                XmlAttributeAttribute attributeAttribute => DeserializeValue(source, targetMember, attributeAttribute, typeMap, context),
                XmlElementAttribute elementAttribute => DeserializeValue(source, targetMember, elementAttribute, typeMap, context),
                XmlListElementAttribute listElementAttribute => DeserializeValue(source, targetMember, listElementAttribute, typeMap, context),
                XmlCDataAttribute cdataElementAttribute => DeserializeValue(source, targetMember, cdataElementAttribute, typeMap, context),
                _ => throw new XmlException($"Unsupported XML deserialization attribute of type {targetMember.Attribute.GetType().Name}.")
            };

            // Also returns members that are not present, which are left untouched.
            if (result != null)
            {
                return result;
            }

            if (SupportsRequiredValues && !RequiredValueFeature.IsValueValid(typeMap.Type, targetMember, null))
            {
                throw new SerializationException($"The member '{targetMember.Member.Name}' is marked as required on type {targetMember.Member.DeclaringType?.Name} but the value is null in the source.");
            }

            if (!SerializationUtilities.IsNullableType(targetMember.MemberType))
            {
                throw new SerializationException(GetNullNotAllowedMessage(targetMember));
            }

            return null;
        }

        private object DeserializeValue(XElement source, ISerializableMember memberInfo, XmlAttributeAttribute attributeInfo, ISerializationReflectionMap typeMap, in SerializationContext context)
        {
            XAttribute attribute = source.Attribute(GetElementKey(attributeInfo, memberInfo.Member));
            if (attribute != null)
            {
                return Serializer.Deserialize(memberInfo.MemberType, attribute.Value, context.WithDefinition(GetXmlDefinition(context).AttributeSerializationDefinition));
            }

            return HandleMissingMember(memberInfo, typeMap);
        }

        private object DeserializeValue(XElement source, ISerializableMember memberInfo, XmlElementAttribute elementInfo, ISerializationReflectionMap typeMap, in SerializationContext context)
        {
            XElement childElement = source.Element(GetElementKey(elementInfo, memberInfo.Member));
            if (childElement != null)
            {
                // A nil element is checked by the caller rather than by the deserializer, so that the error names the member.
                return XmlUtilities.IsNil(childElement) ? null : Serializer.Deserialize(memberInfo.MemberType, XmlUtilities.GetDeserializableValue(childElement, memberInfo.MemberType), context);
            }

            return HandleMissingMember(memberInfo, typeMap);
        }

        private object DeserializeValue(XElement source, ISerializableMember memberInfo, XmlListElementAttribute listElementInfo, ISerializationReflectionMap typeMap, in SerializationContext context)
        {
            // A list interface such as IList<T> is accepted as well: a list is created for it.
            if (!typeof(IList).IsAssignableFrom(memberInfo.MemberType) && !SerializationUtilities.TryGetSequenceInstanceType(memberInfo.MemberType, out _))
            {
                throw new XmlException($"Member {memberInfo.Member.Name} of type {memberInfo.Member.DeclaringType?.Name} is marked as an XML List, but is neither a list nor a list interface to receive these values.");
            }

            XElement childElement = source.Element(GetElementKey(listElementInfo, memberInfo.Member));
            if (childElement != null)
            {
                return XmlUtilities.IsNil(childElement) ? null : Serializer.Deserialize(memberInfo.MemberType, childElement, context);
            }

            return HandleMissingMember(memberInfo, typeMap);
        }

        private object DeserializeValue(XElement source, ISerializableMember memberInfo, XmlCDataAttribute cdataInfo, ISerializationReflectionMap typeMap, in SerializationContext context)
        {
            XElement childElement = source.Element(GetElementKey(cdataInfo, memberInfo.Member));
            if (childElement == null)
            {
                return HandleMissingMember(memberInfo, typeMap);
            }

            if (XmlUtilities.IsNil(childElement))
            {
                return null;
            }

            // Find the first CDATA node in the child elements. Formatted XML documents may contain whitespace elements before the CDATA section is actually reached.
            foreach (XNode node in childElement.Nodes())
            {
                if (node is XCData cdata)
                {
                    return Serializer.Deserialize(memberInfo.MemberType, cdata.Value, context.WithDefinition(GetXmlDefinition(context).CDataSerializationDefinition));
                }
            }

            // An element without a CDATA section holds no value.
            return null;
        }

        /// <summary>
        /// Throws when a required member is missing from the source. Otherwise, signals that the member should be left untouched,
        /// so that deserializing into an existing instance keeps the values not present in the data.
        /// </summary>
        private object HandleMissingMember(ISerializableMember memberInfo, ISerializationReflectionMap typeMap)
        {
            if (SupportsRequiredValues && typeMap.IsMemberRequired(memberInfo.Member, RequiredValueFeature.RequiredValueAttribute))
            {
                throw new SerializationException($"The member '{memberInfo.Member.Name}' is marked as required on type {memberInfo.Member.DeclaringType?.Name} but is not present in the source.");
            }

            return NotPresent;
        }

        /// <summary>
        /// The XML definition of the context, which holds the definitions for attributes and CDATA sections.
        /// </summary>
        private static IXmlSerializationDefinition GetXmlDefinition(in SerializationContext context)
        {
            if (context.Definition is IXmlSerializationDefinition xmlDefinition)
            {
                return xmlDefinition;
            }

            throw new XmlException($"The {nameof(XmlCustomObjectProcessor)} requires a serialization definition that implements {nameof(IXmlSerializationDefinition)}, but got one of type {context.Definition?.GetType().Name ?? "null"}.");
        }

        private static string GetElementKey(AbstractXmlMemberAttribute xmlAttribute, MemberInfo member)
        {
            return !string.IsNullOrWhiteSpace(xmlAttribute.Key) ? xmlAttribute.Key : member.Name;
        }
    }
}
