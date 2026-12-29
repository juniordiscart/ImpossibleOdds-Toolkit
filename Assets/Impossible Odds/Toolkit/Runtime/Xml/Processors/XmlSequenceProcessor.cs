using System;
using System.Collections;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlSequenceProcessor : ISerializationProcessor, IDeserializationToTargetProcessor
	{
		public IParallelProcessingFeature ParallelProcessingFeature { get; set; }

		/// <inheritdoc />
		public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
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

		/// <summary>
		/// Serialize the object, which this processor accepts.
		/// </summary>
		protected virtual object Serialize(object objectToSerialize, in SerializationContext context)
		{
			// Accept null values.
			if ((objectToSerialize == null))
			{
				return null;
			}

			// Process each entry in the list to a xml element.
			XElement listRoot = new XElement("ListElement"); // Create a default-named list-root element.
			SerializeEntriesInto((IList)objectToSerialize, listRoot, context);
			return listRoot;
		}

		/// <summary>
		/// Serialize each entry of the list as a child element of the list element.
		/// </summary>
		internal void SerializeEntriesInto(IList sourceValues, XElement listRoot, in SerializationContext context)
		{
			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceValues.Count))
			{
				listRoot.Add(SerializeInParallel(sourceValues, context));
			}
			else
			{
				for (int index = 0; index < sourceValues.Count; ++index)
				{
					listRoot.Add(SerializeEntry(sourceValues[index], context));
				}
			}
		}

		/// <inheritdoc />
		public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			if (!CanDeserialize(targetType, dataToDeserialize, context.Definition))
			{
				result = null;
				return false;
			}

			result = Deserialize(targetType, dataToDeserialize, context);
			return true;
		}

		/// <summary>
		/// Deserialize the data to a new instance of the target type, which this processor accepts.
		/// </summary>
		protected virtual object Deserialize(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			// If the value is null, it can just return here already.
			if (dataToDeserialize == null)
			{
				return null;
			}

			// The accepted target type may be an interface, e.g. IList<T>, for which another type is created.
			// Arrays are sized to the data.
			SerializationUtilities.TryGetSequenceInstanceType(targetType, out Type instanceType);
			IList targetCollection =
				instanceType.IsArray ?
				Array.CreateInstance(instanceType.GetElementType(), XmlUtilities.CountElements((XElement)dataToDeserialize)) :
				(IList)Activator.CreateInstance(instanceType, true);

			DeserializeInto(targetCollection, dataToDeserialize, context);
			return targetCollection;
		}

		/// <inheritdoc />
		public bool TryDeserialize(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			if (!CanDeserialize(deserializationTarget, dataToDeserialize, context.Definition))
			{
				return false;
			}

			DeserializeInto(deserializationTarget, dataToDeserialize, context);
			return true;
		}

		/// <summary>
		/// Apply the data onto the existing target, which this processor accepts.
		/// </summary>
		protected virtual void DeserializeInto(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			// If there is nothing to do...
			if (dataToDeserialize == null)
			{
				return;
			}

			XElement sourceXml = (XElement)dataToDeserialize;
			IList targetValues = (IList)deserializationTarget;
			ListCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetValues);
			int entryCount = XmlUtilities.CountElements(sourceXml);

			// The data replaces the contents of the target, rather than being merged with them.
			SerializationUtilities.ClearForDeserialization(targetValues, entryCount);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, entryCount))
			{
				DeserializeInParallel(sourceXml, targetValues, collectionInfo, context);
			}
			else
			{
				int index = 0;
				foreach (XElement sourceElement in sourceXml.Elements())
				{
					SerializationUtilities.InsertInList(targetValues, collectionInfo, index, DeserializeEntry(sourceElement, collectionInfo, context));
					++index;
				}
			}
		}

		/// <summary>
		/// Each entry writes to its own slot, so that no locking is needed and the order of the entries is kept.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private XElement[] SerializeInParallel(IList sourceValues, in SerializationContext context)
		{
			XElement[] results = new XElement[sourceValues.Count];
			ParallelProcessingFeature.ProcessIndices(context, results.Length, (index, workerContext) => results[index] = SerializeEntry(sourceValues[index], workerContext));
			return results;
		}

		/// <summary>
		/// Processes the entries into slots first, and inserts them in order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void DeserializeInParallel(XElement sourceXml, IList targetValues, ListCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			XElement[] sourceElements = sourceXml.Elements().ToArray();
			object[] values = new object[sourceElements.Length];
			ParallelProcessingFeature.ProcessIndices(context, values.Length, (index, workerContext) => values[index] = DeserializeEntry(sourceElements[index], collectionInfo, workerContext));

			for (int index = 0; index < values.Length; index++)
			{
				SerializationUtilities.InsertInList(targetValues, collectionInfo, index, values[index]);
			}
		}

		private XElement SerializeEntry(object sourceValue, in SerializationContext context)
		{
			object processedValue = Serializer.Serialize(sourceValue, context);

			// Null entries are marked as such, so that they can be told apart from empty values.
			if (processedValue == null)
			{
				return XmlUtilities.CreateNilElement(XmlListElementAttribute.DefaultListEntryName);
			}

			// If the processed value is not yet a xml element already, then create one.
			return processedValue as XElement ?? new XElement(XmlListElementAttribute.DefaultListEntryName, processedValue);
		}

		private object DeserializeEntry(XElement xmlEntry, ListCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			object processedValue = XmlUtilities.GetDeserializableValue(xmlEntry, collectionInfo.elementType);
			return Serializer.Deserialize(collectionInfo.elementType, processedValue, context);
		}
	
		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return (definition is IXmlSerializationDefinition) && (objectToSerialize is null or IList);
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			// Only accepted when a list can be created for the target type, so that another processor may handle it otherwise.
			return (definition is IXmlSerializationDefinition) && SerializationUtilities.TryGetSequenceInstanceType(targetType, out _) && (dataToDeserialize is null or XElement);
		}
		
		/// <summary>
		/// Does this processor accept the data to apply onto the existing target?
		/// </summary>
		public virtual bool CanDeserialize(object deserializationTarget, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// The target exists already, so whether one could be created for its type doesn't matter.
			return (definition is IXmlSerializationDefinition) && (deserializationTarget is IList) && (dataToDeserialize is null or XElement);
		}
	}
}