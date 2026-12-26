using System;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A deserialization processor that handles null values.
	/// If the target is a nullable type, null will be returned, otherwise, if the target
	/// is a value type, the default value for that type will be set on the target.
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
			return targetType.IsValueType ? SerializationUtilities.CreateInstance(targetType) : null;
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