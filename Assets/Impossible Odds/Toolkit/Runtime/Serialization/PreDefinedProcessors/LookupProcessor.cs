using System;
using System.Collections;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor for dictionary-like data structures.
	/// </summary>
	public class LookupProcessor : ISerializationProcessor, IDeserializationToTargetProcessor
	{
		public IParallelProcessingFeature ParallelProcessingFeature { get; set; }
		public ILookupSerializationConfiguration Configuration { get; }

		public LookupProcessor(ILookupSerializationConfiguration configuration)
		{
			configuration.ThrowIfNull(nameof(configuration));
			Configuration = configuration;
		}

		/// <inheritdoc />
		public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			if (!CanSerialize(objectToSerialize, context.Definition))
			{
				result = null;
				return false;
			}

			result = Serialize(objectToSerialize, context);
			return true;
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

			// Take the key-value pairs from the original source values and process
			// them individually to data that is accepted by the serialization definition
			// and is accepted by the underlying type restrictions of the result collection.
			IDictionary sourceValues = (IDictionary)objectToSerialize;
			IDictionary processedValues = Configuration.CreateLookupInstance(sourceValues.Count);
			DictionaryCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(processedValues);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceValues.Count))
			{
				SerializeInParallel(sourceValues, processedValues, collectionInfo, context);
			}
			else
			{
				foreach (DictionaryEntry entry in sourceValues)
				{
					object processedKey = Serializer.Serialize(entry.Key, context);
					object processedValue = Serializer.Serialize(entry.Value, context);
					SerializationUtilities.InsertInLookup(processedValues, collectionInfo, processedKey, processedValue);
				}
			}

			return processedValues;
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
			// If the value is null, we can just return already.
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

			IDictionary sourceValues = (IDictionary)dataToDeserialize;
			IDictionary targetValues = (IDictionary)deserializationTarget;
			DictionaryCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetValues);

			// The data replaces the contents of the target, rather than being merged with them.
			SerializationUtilities.ClearForDeserialization(targetValues);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceValues.Count))
			{
				DeserializeInParallel(sourceValues, targetValues, collectionInfo, context);
			}
			else
			{
				foreach (DictionaryEntry entry in sourceValues)
				{
					object processedKey = Serializer.Deserialize(collectionInfo.keyType, entry.Key, context);
					object processedValue = Serializer.Deserialize(collectionInfo.valueType, entry.Value, context);
					SerializationUtilities.InsertInLookup(targetValues, collectionInfo, processedKey, processedValue);
				}
			}
		}

		/// <summary>
		/// Processes the entries into slots first, and inserts them in the original order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void SerializeInParallel(IDictionary sourceValues, IDictionary processedValues, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			DictionaryEntry[] entries = SerializationUtilities.GetEntries(sourceValues);
			object[] keys = new object[entries.Length];
			object[] values = new object[entries.Length];
			ParallelProcessingFeature.ProcessIndices(context, entries.Length, (index, workerContext) =>
			{
				keys[index] = Serializer.Serialize(entries[index].Key, workerContext);
				values[index] = Serializer.Serialize(entries[index].Value, workerContext);
			});

			for (int index = 0; index < entries.Length; ++index)
			{
				SerializationUtilities.InsertInLookup(processedValues, collectionInfo, keys[index], values[index]);
			}
		}

		/// <summary>
		/// Processes the entries into slots first, and inserts them in the original order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void DeserializeInParallel(IDictionary sourceValues, IDictionary targetValues, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			DictionaryEntry[] entries = SerializationUtilities.GetEntries(sourceValues);
			object[] keys = new object[entries.Length];
			object[] values = new object[entries.Length];
			ParallelProcessingFeature.ProcessIndices(context, entries.Length, (index, workerContext) =>
			{
				keys[index] = Serializer.Deserialize(collectionInfo.keyType, entries[index].Key, workerContext);
				values[index] = Serializer.Deserialize(collectionInfo.valueType, entries[index].Value, workerContext);
			});

			for (int index = 0; index < entries.Length; ++index)
			{
				SerializationUtilities.InsertInLookup(targetValues, collectionInfo, keys[index], values[index]);
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return objectToSerialize is null or IDictionary;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			// Only accepted when a dictionary can be created for the target type, so that another processor may handle it otherwise.
			return SerializationUtilities.TryGetLookupInstanceType(targetType, out _) && (dataToDeserialize is null or IDictionary);
		}
		
		/// <summary>
		/// Does this processor accept the data to apply onto the existing target?
		/// </summary>
		public bool CanDeserialize(object deserializationTarget, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// The target exists already, so whether one could be created for its type doesn't matter.
			return (deserializationTarget is IDictionary) && (dataToDeserialize is null or IDictionary);
		}
	}
}