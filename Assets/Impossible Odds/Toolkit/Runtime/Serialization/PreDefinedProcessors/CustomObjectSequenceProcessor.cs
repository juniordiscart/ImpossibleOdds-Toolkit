using System;
using System.Collections;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor to process custom object to list-like data structures.
	/// </summary>
	public class CustomObjectSequenceProcessor : AbstractCustomObjectProcessor, ISerializationProcessor, IDeserializationToTargetProcessor
	{
		public bool SupportsTypeResolution => TypeResolutionFeature != null;

		public bool SupportsParallelProcessing => ParallelProcessingFeature is { Enabled: true };

		public ISequenceTypeResolutionFeature TypeResolutionFeature { get; set; }

		public IParallelProcessingFeature ParallelProcessingFeature { get; set; }

		public ISequenceSerializationConfiguration Configuration { get; }

		public bool RequiresMarking { get; }

		public CustomObjectSequenceProcessor(ISequenceSerializationConfiguration configuration, bool requiresMarking = true)
		{
			configuration.ThrowIfNull(nameof(configuration));
			RequiresMarking = requiresMarking;
			Configuration = configuration;
		}

		/// <inheritdoc />
		public override bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			if (!CanSerialize(objectToSerialize, context.Definition))
			{
				result = null;
				return false;
			}

			result = Serialize(objectToSerialize, context);
			return true;
		}

		/// <inheritdoc />
		public override bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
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
			DeserializeInto(targetInstance, (IList)dataToDeserialize, context);
			result = targetInstance;
			return true;
		}

		/// <inheritdoc />
		public bool TryDeserialize(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			// Resolved with the context of the call, rather than through the hook, which starts from a context of its own.
			if ((deserializationTarget == null) || !TryResolveInstanceType(deserializationTarget.GetType(), dataToDeserialize, context, out _))
			{
				return false;
			}

			// If the source value is null, then there is little to do.
			if (dataToDeserialize != null)
			{
				DeserializeInto(deserializationTarget, (IList)dataToDeserialize, context);
			}

			return true;
		}

		/// <inheritdoc />
		public override bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// Either the object is null - which is accepted,
			// or the object does not require class marking,
			// or it requires class marking and it is class marked.
			return
				(objectToSerialize == null) ||
				!RequiresMarking ||
				SerializationUtilities.GetTypeMap(objectToSerialize.GetType()).IsMarkedWith(Configuration.TypeMarkingAttribute);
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

			// Check how many elements need to be stored.
			int sequenceSize = Math.Max((SupportsTypeResolution ? TypeResolutionFeature.TypeResolutionIndex : 0), Configuration.GetMaxDefinedIndex(objectToSerialize.GetType()));
			sequenceSize += (sequenceSize >= 0) ? 1 : 0;    // Increase by 1 because of 0-based index.

			// Create the collection of result values.
			IList targetSequence = Configuration.CreateSequenceInstance(sequenceSize);

			InvokeOnSerializationCallback(objectToSerialize, targetSequence);
			SerializeMembers(objectToSerialize, targetSequence, context);
			InvokeOnSerializedCallback(objectToSerialize, targetSequence);
			return targetSequence;
		}

		/// <summary>
		/// Apply the data onto the existing target, which this processor accepts.
		/// </summary>
		protected virtual void DeserializeInto(object deserializationTarget, IList source, in SerializationContext context)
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

			switch (dataToDeserialize)
			{
				case null:
					instanceType = targetType;
					return SerializationUtilities.IsNullableType(targetType);
				case IList list:
					instanceType = ResolveTypeFromSequence(targetType, list, context);
					return !RequiresMarking || SerializationUtilities.GetTypeMap(instanceType).IsMarkedWith(Configuration.TypeMarkingAttribute);
				default:
					instanceType = null;
					return false;
			}
		}

		private void SerializeMembers(object source, IList targetSequence, in SerializationContext context)
		{
			ListCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetSequence);

			// Get the members that will be inserted in the collection. Filter out duplicate indices.
			ISerializableMember[] sourceMembers = SerializationUtilities.GetTypeMap(source.GetType()).GetUniqueSerializableMembers(Configuration.MemberAttribute);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceMembers.Length))
			{
				SerializeInParallel(source, sourceMembers, targetSequence, collectionInfo, context);
			}
			else
			{
				foreach (ISerializableMember sourceMember in sourceMembers)
				{
					object processedValue = Serializer.Serialize(sourceMember.GetValue(source), context);
					SerializationUtilities.InsertInList(targetSequence, collectionInfo, Configuration.GetIndex(sourceMember), processedValue, context.Definition.FormatProvider);
				}
			}

			if (SupportsTypeResolution)
			{
				TypeResolutionFeature.InsertTypeInData(source.GetType(), targetSequence, context);
			}
		}

		/// <summary>
		/// Processes the members into slots first, and inserts them afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void SerializeInParallel(object source, ISerializableMember[] sourceMembers, IList targetSequence, ListCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			object[] results = new object[sourceMembers.Length];
			ParallelProcessingFeature.ProcessIndices(context, results.Length, (index, workerContext) => results[index] = Serializer.Serialize(sourceMembers[index].GetValue(source), workerContext));

			for (int index = 0; index < sourceMembers.Length; ++index)
			{
				SerializationUtilities.InsertInList(targetSequence, collectionInfo, Configuration.GetIndex(sourceMembers[index]), results[index], context.Definition.FormatProvider);
			}
		}

		private void DeserializeMembers(object target, IList source, in SerializationContext context)
		{
			// Get all the fields that would like to get their value filled in.
			ISerializableMember[] targetMembers = SerializationUtilities.GetTypeMap(target.GetType()).GetSerializableMembers(Configuration.MemberAttribute);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, targetMembers.Length))
			{
				DeserializeInParallel(target, targetMembers, source, context);
			}
			else
			{
				foreach (ISerializableMember targetMember in targetMembers)
				{
					int index = Configuration.GetIndex(targetMember);
					if (source.Count > index)
					{
						targetMember.SetValue(target, DeserializeMember(source, targetMember, index, context));
					}
				}
			}
		}

		/// <summary>
		/// Processes the members into slots first, and assigns them afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void DeserializeInParallel(object target, ISerializableMember[] targetMembers, IList source, in SerializationContext context)
		{
			bool[] found = new bool[targetMembers.Length];
			object[] results = new object[targetMembers.Length];
			ParallelProcessingFeature.ProcessIndices(context, targetMembers.Length, (memberIndex, workerContext) =>
			{
				int sourceIndex = Configuration.GetIndex(targetMembers[memberIndex]);
				found[memberIndex] = source.Count > sourceIndex;
				if (found[memberIndex])
				{
					results[memberIndex] = DeserializeMember(source, targetMembers[memberIndex], sourceIndex, workerContext);
				}
			});

			for (int memberIndex = 0; memberIndex < targetMembers.Length; ++memberIndex)
			{
				if (found[memberIndex])
				{
					targetMembers[memberIndex].SetValue(target, results[memberIndex]);
				}
			}
		}

		private object DeserializeMember(IList source, ISerializableMember targetMember, int index, in SerializationContext context)
		{
			// If the result is null, get the default value for that type.
			return
				Serializer.Deserialize(targetMember.MemberType, source[index], context) ??
				SerializationUtilities.GetDefaultValue(targetMember.MemberType);
		}

		private Type ResolveTypeFromSequence(Type targetType, IList source, in SerializationContext context)
		{
			return SupportsTypeResolution ? TypeResolutionFeature.FindTypeInSourceData(targetType, source, context) : targetType;
		}
	}
}