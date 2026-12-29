using System;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A deserialization processor that handles null values.
	/// If the target type can hold null, null is returned. Otherwise, e.g. for an int, a <see cref="SerializationException"/> is thrown.
	/// </summary>
	public class NullValueProcessor : IDeserializationProcessor
	{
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
			// Like other serializers, a null value isn't silently replaced by a default value.
			if (!SerializationUtilities.IsNullableType(targetType))
			{
				throw new SerializationException($"A null value can't be deserialized into type {targetType.Name}, as it can't hold null.");
			}

			return null;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));
			return (dataToDeserialize == null);
		}
	}
}