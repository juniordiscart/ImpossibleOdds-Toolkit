using System;
using System.Collections;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor for list-like data structures.
	/// </summary>
	public class SequenceProcessor : ISerializationProcessor, IDeserializationToTargetProcessor
	{
		public ISequenceSerializationConfiguration Configuration { get; }
		public IParallelProcessingFeature ParallelProcessingFeature { get; set; }

		public SequenceProcessor(ISequenceSerializationConfiguration configuration)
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

			// Take the values from the original source values and process
			// them individually to data that is accepted by the serialization definition
			// and is accepted by the underlying type restrictions of the result collection.
			IList sourceValues = (IList)objectToSerialize;
			IList processedValues = Configuration.CreateSequenceInstance(sourceValues.Count);
			ListCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(processedValues);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceValues.Count))
			{
				SerializeInParallel(sourceValues, processedValues, collectionInfo, context);
			}
			else
			{
				for (int index = 0; index < sourceValues.Count; ++index)
				{
					object processedValue = Serializer.Serialize(sourceValues[index], context);
					SerializationUtilities.InsertInList(processedValues, collectionInfo, index, processedValue);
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
			// If the value is null, we can just assign it.
			if (dataToDeserialize == null)
			{
				return null;
			}

			// The accepted target type may be an interface, e.g. IList<T>, for which another type is created.
			// Arrays are sized to the data.
			SerializationUtilities.TryGetSequenceInstanceType(targetType, out Type instanceType);
			IList targetCollection =
				instanceType.IsArray ?
				Array.CreateInstance(instanceType.GetElementType(), ((IList)dataToDeserialize).Count) :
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

			IList sourceValues = (IList)dataToDeserialize;
			IList targetValues = (IList)deserializationTarget;
			ListCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetValues);

			// The data replaces the contents of the target, rather than being merged with them.
			SerializationUtilities.ClearForDeserialization(targetValues, sourceValues.Count);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceValues.Count))
			{
				DeserializeInParallel(sourceValues, targetValues, collectionInfo, context);
			}
			else
			{
				for (int index = 0; index < sourceValues.Count; ++index)
				{
					object processedValue = collectionInfo.PostProcessValue(Serializer.Deserialize(collectionInfo.elementType, sourceValues[index], context));
					SerializationUtilities.InsertInList(targetValues, collectionInfo, index, processedValue);
				}
			}
		}

		/// <summary>
		/// Processes the values into slots first, and inserts them in order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void SerializeInParallel(IList sourceValues, IList processedValues, ListCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			object[] results = new object[sourceValues.Count];
			ParallelProcessingFeature.ProcessIndices(context, results.Length, (index, workerContext) => results[index] = Serializer.Serialize(sourceValues[index], workerContext));

			for (int index = 0; index < results.Length; ++index)
			{
				SerializationUtilities.InsertInList(processedValues, collectionInfo, index, results[index]);
			}
		}

		/// <summary>
		/// Processes the values into slots first, and inserts them in order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void DeserializeInParallel(IList sourceValues, IList targetValues, ListCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			object[] results = new object[sourceValues.Count];
			ParallelProcessingFeature.ProcessIndices(context, results.Length, (index, workerContext) => results[index] = collectionInfo.PostProcessValue(Serializer.Deserialize(collectionInfo.elementType, sourceValues[index], workerContext)));

			for (int index = 0; index < results.Length; ++index)
			{
				SerializationUtilities.InsertInList(targetValues, collectionInfo, index, results[index]);
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return objectToSerialize is null or IList;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			// Only accepted when a list can be created for the target type, so that another processor may handle it otherwise.
			return SerializationUtilities.TryGetSequenceInstanceType(targetType, out _) && (dataToDeserialize is null or IList);
		}
		
		/// <summary>
		/// Does this processor accept the data to apply onto the existing target?
		/// </summary>
		public bool CanDeserialize(object deserializationTarget, object dataToDeserialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// The target exists already, so whether one could be created for its type doesn't matter.
			return (deserializationTarget is IList) && (dataToDeserialize is null or IList);
		}
	}
}