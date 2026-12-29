using System;
using System.Collections;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor to process custom object to dictionary-like data structures.
	/// </summary>
	public class CustomObjectLookupProcessor : AbstractCustomObjectProcessor, IDeserializationToTargetProcessor
	{
		public bool SupportsTypeResolution => TypeResolutionFeature != null;

		public bool SupportsRequiredValues => RequiredValueFeature != null;

		public bool ParallelProcessingEnabled => ParallelProcessingFeature is { Enabled: true };

		public IRequiredValueFeature RequiredValueFeature { get; set; }

		public IParallelProcessingFeature ParallelProcessingFeature { get; set; }

		/// <summary>
		/// Decides whether members with a null value are written or left out. Without it, null values are written.
		/// </summary>
		public INullValueHandlingFeature NullValueHandlingFeature { get; set; }

		public ILookupTypeResolutionFeature TypeResolutionFeature { get; set; }

		public ILookupSerializationConfiguration Configuration { get; }


		/// <summary>
		/// Are objects being processed required to be marked with a processing attribute?
		/// </summary>
		public bool RequiresMarking { get; }

		public CustomObjectLookupProcessor(ILookupSerializationConfiguration configuration, bool requiresObjectMarking = true)
		{
			configuration.ThrowIfNull(nameof(configuration));

			RequiresMarking = requiresObjectMarking;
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
			DeserializeInto(targetInstance, (IDictionary)dataToDeserialize, context);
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
				DeserializeInto(deserializationTarget, (IDictionary)dataToDeserialize, context);
			}

			return true;
		}

		/// <inheritdoc />
		public override bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			// Either the object is null - which is accepted,
			// or the object does not require class marking,
			// or it requires class marking, and it is class marked.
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

			ThrowIfTypeKeyOverlapsMember(objectToSerialize.GetType());
			ISerializableMember[] sourceMembers = SerializationUtilities.GetTypeMap(objectToSerialize.GetType()).GetUniqueSerializableMembers(Configuration.MemberAttribute);
			IDictionary targetLookup = Configuration.CreateLookupInstance(sourceMembers.Length + 1); // Include capacity for type information.

			InvokeOnSerializationCallback(objectToSerialize, targetLookup);
			SerializeMembers(objectToSerialize, targetLookup, context);
			InvokeOnSerializedCallback(objectToSerialize, targetLookup);
			return targetLookup;
		}

		/// <summary>
		/// Apply the data onto the existing target, which this processor accepts.
		/// </summary>
		protected virtual void DeserializeInto(object deserializationTarget, IDictionary source, in SerializationContext context)
		{
			ThrowIfTypeKeyOverlapsMember(deserializationTarget.GetType());
			InvokeOnDeserializationCallback(deserializationTarget, source);
			DeserializeMembers(deserializationTarget, source, context);
			InvokeOnDeserializedCallback(deserializationTarget, source);
		}

		/// <summary>
		/// Type information stored under the default key of the type resolution feature would overwrite a member with that key, or be read from it.
		/// Only an explicit key override may share its key with a member, which then holds the type information.
		/// The base types are checked as well, as data deserialized to a base type is checked for the type information of all its sub-types.
		/// </summary>
		private void ThrowIfTypeKeyOverlapsMember(Type type)
		{
			if (!SupportsTypeResolution)
			{
				return;
			}

			ILookupTypeResolutionParameter defaultKeyParameter = null;
			// Stops before object and ValueType, as every type marker in the project applies to them.
			for (Type current = type; (current != null) && (current != typeof(object)) && (current != typeof(ValueType)) && (defaultKeyParameter == null); current = current.BaseType)
			{
				foreach (ITypeResolutionParameter parameter in SerializationUtilities.GetTypeMap(current).GetTypeResolutionParameters(TypeResolutionFeature.TypeResolutionAttribute))
				{
					if ((parameter is ILookupTypeResolutionParameter lookupParameter) && (lookupParameter.KeyOverride == null))
					{
						defaultKeyParameter = lookupParameter;
						break;
					}
				}
			}

			if (defaultKeyParameter == null)
			{
				return;
			}

			object typeKey = TypeResolutionFeature.TypeResolutionKey;
			foreach (ISerializableMember member in SerializationUtilities.GetTypeMap(type).GetSerializableMembers(Configuration.MemberAttribute))
			{
				if (Equals(Configuration.GetLookupKey(member), typeKey))
				{
					throw new SerializationException($"The member '{member.Member.Name}' of type {member.Member.DeclaringType?.Name} is stored under the key '{typeKey}', which is where the type information for {defaultKeyParameter.Target.Name} is stored by default. Give the member another key, or set the {nameof(ILookupTypeResolutionParameter.KeyOverride)} of the type information to '{typeKey}' if the member is meant to hold it.");
				}
			}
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
				case IDictionary dictionary:
					// Checked before resolving, as an overlapping member would be read as type information.
					ThrowIfTypeKeyOverlapsMember(targetType);
					instanceType =
						SupportsTypeResolution ?
							TypeResolutionFeature.FindTypeInSourceData(targetType, dictionary, context) :
							targetType;

					return !RequiresMarking || SerializationUtilities.GetTypeMap(instanceType).IsMarkedWith(Configuration.TypeMarkingAttribute);
				default:
					instanceType = null;
					return false;
			}
		}

		private void SerializeMembers(object source, IDictionary targetLookup, in SerializationContext context)
		{
			ISerializableMember[] sourceMembers = SerializationUtilities.GetTypeMap(source.GetType()).GetUniqueSerializableMembers(Configuration.MemberAttribute);
			DictionaryCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetLookup);

			// Process the source key and value pairs.
			if (ParallelProcessingFeature.ShouldProcessInParallel(context, sourceMembers.Length))
			{
				SerializeInParallel(source, sourceMembers, targetLookup, collectionInfo, context);
			}
			else
			{
				Type sourceType = source.GetType();
				foreach (ISerializableMember sourceMember in sourceMembers)
				{
					object value = sourceMember.GetValue(source);
					if (ShouldSkipMember(sourceType, sourceMember, value))
					{
						continue;
					}

					object processedValue = Serializer.Serialize(value, context);

					object processedKey = Serializer.Serialize(Configuration.GetLookupKey(sourceMember), context);
					if (!targetLookup.Contains(processedKey))
					{
						SerializationUtilities.InsertInLookup(targetLookup, collectionInfo, processedKey, processedValue);
					}
				}
			}

			// Include type information, if available.
			if (SupportsTypeResolution)
			{
				TypeResolutionFeature.InsertTypeInData(source.GetType(), targetLookup, context);
			}
		}

		/// <summary>
		/// Processes the members into slots first, and inserts them in member order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void SerializeInParallel(object source, ISerializableMember[] sourceMembers, IDictionary targetLookup, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			Type sourceType = source.GetType();
			object[] keys = new object[sourceMembers.Length];
			object[] values = new object[sourceMembers.Length];
			bool[] skipped = new bool[sourceMembers.Length];
			ParallelProcessingFeature.ProcessIndices(context, sourceMembers.Length, (index, workerContext) =>
			{
				object value = sourceMembers[index].GetValue(source);
				skipped[index] = ShouldSkipMember(sourceType, sourceMembers[index], value);
				if (!skipped[index])
				{
					values[index] = Serializer.Serialize(value, workerContext);
					keys[index] = Serializer.Serialize(Configuration.GetLookupKey(sourceMembers[index]), workerContext);
				}
			});

			for (int index = 0; index < sourceMembers.Length; ++index)
			{
				if (!skipped[index] && !targetLookup.Contains(keys[index]))
				{
					SerializationUtilities.InsertInLookup(targetLookup, collectionInfo, keys[index], values[index]);
				}
			}
		}

		/// <summary>
		/// A member with a null value is left out of the data when the null value handling says so, unless it is required.
		/// The decision is based on the member's own value, so a value that is serialized to null is still written.
		/// </summary>
		private bool ShouldSkipMember(Type sourceType, ISerializableMember sourceMember, object value)
		{
			return
				(value == null) &&
				!ShouldWriteNullMember(sourceType, sourceMember, RequiredValueFeature, NullValueHandlingFeature);
		}

		private void DeserializeMembers(object target, IDictionary source, in SerializationContext context)
		{
			// Get all the fields that would like to get their value filled in.
			Type targetType = target.GetType();
			ISerializableMember[] targetMembers = SerializationUtilities.GetTypeMap(targetType).GetSerializableMembers(Configuration.MemberAttribute);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, targetMembers.Length))
			{
				DeserializeInParallel(target, targetMembers, source, context);
			}
			else
			{
				foreach (ISerializableMember targetMember in targetMembers)
				{
					if (ContainsKey(source, targetType, targetMember))
					{
						targetMember.SetValue(target, DeserializeMember(source, targetType, targetMember, context));
					}
				}
			}
		}

		/// <summary>
		/// Processes the members into slots first, and assigns them afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void DeserializeInParallel(object target, ISerializableMember[] targetMembers, IDictionary source, in SerializationContext context)
		{
			Type targetType = target.GetType();
			bool[] found = new bool[targetMembers.Length];
			object[] results = new object[targetMembers.Length];
			ParallelProcessingFeature.ProcessIndices(context, targetMembers.Length, (index, workerContext) =>
			{
				found[index] = ContainsKey(source, targetType, targetMembers[index]);
				if (found[index])
				{
					results[index] = DeserializeMember(source, targetType, targetMembers[index], workerContext);
				}
			});

			for (int index = 0; index < targetMembers.Length; ++index)
			{
				if (found[index])
				{
					targetMembers[index].SetValue(target, results[index]);
				}
			}
		}

		private bool ContainsKey(IDictionary source, Type targetType, ISerializableMember targetMember)
		{
			object key = Configuration.GetLookupKey(targetMember);

			// See whether the source contains a value for this field.
			if (source.Contains(key))
			{
				return true;
			}

			// Check whether this field is marked as required.
			if (SupportsRequiredValues && RequiredValueFeature.IsMemberRequired(targetType, targetMember))
			{
				throw new SerializationException($"The member '{targetMember.Member.Name}' is marked as required on type {targetMember.Member.DeclaringType.Name} but is not present in the source.");
			}

			// A member that isn't required is left untouched.
			return false;
		}

		private object DeserializeMember(IDictionary source, Type targetType, ISerializableMember targetMember, in SerializationContext context)
		{
			// A null value is checked here rather than by the deserializer, so that the error names the member.
			object sourceValue = source[Configuration.GetLookupKey(targetMember)];
			object result = (sourceValue != null) ? Serializer.Deserialize(targetMember.MemberType, sourceValue, context) : null;

			if (result != null)
			{
				return result;
			}

			if (SupportsRequiredValues && !RequiredValueFeature.IsValueValid(targetType, targetMember, null))
			{
				throw new SerializationException($"The member '{targetMember.Member.Name}' is marked as required on type {targetMember.Member.DeclaringType.Name} but the value is null in the source.");
			}

			if (!SerializationUtilities.IsNullableType(targetMember.MemberType))
			{
				throw new SerializationException(GetNullNotAllowedMessage(targetMember));
			}

			return null;
		}
	}
}