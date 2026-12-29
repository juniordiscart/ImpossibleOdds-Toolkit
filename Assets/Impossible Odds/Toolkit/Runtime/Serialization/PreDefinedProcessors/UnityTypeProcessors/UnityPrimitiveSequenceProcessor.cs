using System;
using System.Collections;

namespace ImpossibleOdds.Serialization.Processors
{
	public abstract class UnityPrimitiveSequenceProcessor<T> : ISerializationProcessor, IDeserializationProcessor
	{
		public ISequenceSerializationConfiguration Configuration { get; }
		
		/// <summary>
		/// The required size for the sequence, as defined by the type that's being handled.
		/// </summary>
		public abstract int Size { get; }

		protected UnityPrimitiveSequenceProcessor(ISequenceSerializationConfiguration configuration)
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

			result = Serialize((T)objectToSerialize, context);
			return true;
		}

		/// <inheritdoc />
		public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			if (!CanDeserialize(targetType, dataToDeserialize, context.Definition))
			{
				result = null;
				return false;
			}

			IList sequenceData = (IList)dataToDeserialize;
			ThrowIfComponentIsNull(sequenceData);
			result = Deserialize(sequenceData);
			return true;
		}

		/// <summary>
		/// Like any other value type, a component can't hold a null value, and isn't silently replaced by 0.
		/// </summary>
		private static void ThrowIfComponentIsNull(IList sequenceData)
		{
			for (int index = 0; index < sequenceData.Count; ++index)
			{
				if (sequenceData[index] == null)
				{
					throw new SerializationException($"A value of type {typeof(T).Name} can't be deserialized, as its component at index {index} is null.");
				}
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return objectToSerialize is T;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			return
				(typeof(T) == targetType) && // Don't use AssignableFrom here, as it may trigger implicit conversions for certain types, e.g. Vector2 -> Vector3, ect.
				(dataToDeserialize is IList listToDeserialize) &&
				(listToDeserialize.Count == Size);
		}

		/// <summary>
		/// Puts a serialized component of the value at its index in the sequence.
		/// The sequence is filled by index rather than appended to, so that fixed-size sequences, e.g. arrays, work as well.
		/// </summary>
		/// <param name="sequence">The sequence created by the configuration.</param>
		/// <param name="index">The index of the component.</param>
		/// <param name="value">The serialized value of the component.</param>
		/// <param name="context">The context of the current serialization.</param>
		protected void SetElement(IList sequence, int index, object value, in SerializationContext context)
		{
			SerializationUtilities.InsertInList(sequence, SerializationUtilities.GetCollectionTypeInfo(sequence), index, value);
		}

		protected abstract IList Serialize(T value, in SerializationContext context);
		protected abstract T Deserialize(IList sequenceData);
	}
}