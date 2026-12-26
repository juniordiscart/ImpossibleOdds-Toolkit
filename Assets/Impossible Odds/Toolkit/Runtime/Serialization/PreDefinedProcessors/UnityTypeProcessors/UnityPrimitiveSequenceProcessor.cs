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

			result = Deserialize(dataToDeserialize as IList);
			return true;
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

		protected abstract IList Serialize(T value, in SerializationContext context);
		protected abstract T Deserialize(IList sequenceData);
	}
}