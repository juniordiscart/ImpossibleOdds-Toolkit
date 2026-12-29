using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Caching;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlLookupProcessor : ISerializationProcessor, IDeserializationToTargetProcessor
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

			// Process each individual lookup entry.
			XElement lookupRoot = new XElement("LookupElement");   // Create default-named root.
			IDictionary sourceValues = (IDictionary)objectToSerialize;

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceValues.Count))
			{
				lookupRoot.Add(SerializeInParallel(sourceValues, context));
			}
			else
			{
				foreach (DictionaryEntry sourceValue in sourceValues)
				{
					lookupRoot.Add(SerializeMember(sourceValues, sourceValue, context));
				}
			}

			return lookupRoot;
		}

		/// <summary>
		/// Each entry writes to its own slot, so that no locking is needed and the order of the entries is kept.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private XElement[] SerializeInParallel(IDictionary sourceValues, in SerializationContext context)
		{
			DictionaryEntry[] entries = SerializationUtilities.GetEntries(sourceValues);
			XElement[] results = new XElement[entries.Length];
			ParallelProcessingFeature.ProcessIndices(context, entries.Length, (index, workerContext) => results[index] = SerializeMember(sourceValues, entries[index], workerContext));
			return results;
		}

		private XElement SerializeMember(IDictionary dictionary, DictionaryEntry sourceValue, in SerializationContext context)
		{
			object processedKey = Serializer.Serialize(sourceValue.Key, context);
			object processedValue = Serializer.Serialize(sourceValue.Value, context);

			// Keys become element names. Keys that aren't valid names, e.g. numbers or text with spaces, are encoded,
			// e.g. "0" becomes "_x0030_". Keys that are valid names already are kept as they are.
			string keyText = (processedKey as string) ?? Convert.ToString(processedKey, CultureInfo.InvariantCulture);
			if (string.IsNullOrEmpty(keyText))
			{
				throw new XmlException($"A dictionary of type {dictionary.GetType().Name} contains a key that is empty when serialized. Keys are stored as element names, which can't be empty.");
			}

			XName entryName = XmlConvert.EncodeLocalName(keyText);

			// Null values are marked as such, so that they can be told apart from empty values.
			// If the value is already an XElement, then just change the name of the element to that of the key.
			XElement xmlEntry;
			if (processedValue == null)
			{
				xmlEntry = XmlUtilities.CreateNilElement(entryName);
			}
			else if (processedValue is XElement xElement)
			{
				xmlEntry = xElement;
				xmlEntry.Name = entryName;
			}
			else
			{
				xmlEntry = new XElement(entryName, processedValue);
			}

			return xmlEntry;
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
			// If the value is null, it can just return already.
			if (dataToDeserialize == null)
			{
				return null;
			}

			// The accepted target type may be an interface, e.g. IDictionary<TKey, TValue>, for which another type is created.
			SerializationUtilities.TryGetLookupInstanceType(targetType, out Type instanceType);
			IDictionary targetCollection = (IDictionary)Activator.CreateInstance(instanceType, true);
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
			IDictionary targetValues = (IDictionary)deserializationTarget;
			DictionaryCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetValues);

			// The data replaces the contents of the target, rather than being merged with them.
			SerializationUtilities.ClearForDeserialization(targetValues);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, XmlUtilities.CountElements(sourceXml)))
			{
				DeserializeInParallel(sourceXml, targetValues, collectionInfo, context);
			}
			else
			{
				foreach (XElement xmlEntry in sourceXml.Elements())
				{
					SerializationUtilities.InsertInLookup(targetValues, collectionInfo, DeserializeKey(xmlEntry, collectionInfo, context), DeserializeValue(xmlEntry, collectionInfo, context));
				}
			}
		}

		/// <summary>
		/// Processes the entries into slots first, and inserts them in the original order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void DeserializeInParallel(XElement sourceXml, IDictionary targetValues, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			XElement[] sourceElements = sourceXml.Elements().ToArray();
			object[] keys = new object[sourceElements.Length];
			object[] values = new object[sourceElements.Length];
			ParallelProcessingFeature.ProcessIndices(context, sourceElements.Length, (index, workerContext) =>
			{
				keys[index] = DeserializeKey(sourceElements[index], collectionInfo, workerContext);
				values[index] = DeserializeValue(sourceElements[index], collectionInfo, workerContext);
			});

			for (int index = 0; index < sourceElements.Length; index++)
			{
				SerializationUtilities.InsertInLookup(targetValues, collectionInfo, keys[index], values[index]);
			}
		}

		private object DeserializeKey(XElement xmlEntry, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			return Serializer.Deserialize(collectionInfo.keyType, XmlConvert.DecodeName(xmlEntry.Name.LocalName), context);
		}

		private object DeserializeValue(XElement xmlEntry, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			object processedValue = XmlUtilities.GetDeserializableValue(xmlEntry, collectionInfo.valueType);
			return Serializer.Deserialize(collectionInfo.valueType, processedValue, context);
		}
	
		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return (definition is IXmlSerializationDefinition) && (objectToSerialize is null or IDictionary);
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			// Only accepted when a dictionary can be created for the target type, so that another processor may handle it otherwise.
			return (definition is IXmlSerializationDefinition) && SerializationUtilities.TryGetLookupInstanceType(targetType, out _) && (dataToDeserialize is null or XElement);
		}
		
		/// <summary>
		/// Does this processor accept the data to apply onto the existing target?
		/// </summary>
		public virtual bool CanDeserialize(object deserializationTarget, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// The target exists already, so whether one could be created for its type doesn't matter.
			return (definition is IXmlSerializationDefinition) && (deserializationTarget is IDictionary) && (dataToDeserialize is null or XElement);
		}
	}
}