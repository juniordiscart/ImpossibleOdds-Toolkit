using System;
using System.Globalization;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor specifically to process TimeSpan values.
	/// </summary>
	public class TimeSpanProcessor : ISerializationProcessor, IDeserializationProcessor
	{
		/// <summary>
		/// Serialize TimeSpan structs as a string, rather than a long integer of ticks.
		/// </summary>
		public bool PreferStringSerialization { get; set; } = true;

		/// <summary>
		/// The format used for TimeSpan string representation during serialization.
		/// When empty, the culture-invariant constant format ("c") is used, e.g. "1.02:03:04.5000000", which keeps the full precision of the value.
		/// When deserializing, values are read in this format first. Values that don't match it are parsed in any format the invariant culture accepts.
		/// </summary>
		public string Format { get; set; } = string.Empty;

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
			// If the serialization definition supports the TimeSpan-type, then just return already.
			// Otherwise, try to convert it to a string value.
			if (context.Definition.SupportedTypes.Contains(typeof(TimeSpan)))
			{
				return objectToSerialize;
			}

			TimeSpan tsValue = (TimeSpan)objectToSerialize;

			if (PreferStringSerialization && context.Definition.SupportedTypes.Contains(typeof(string)))
			{
				return tsValue.ToString(string.IsNullOrWhiteSpace(Format) ? "c" : Format, CultureInfo.InvariantCulture);
			}

			return tsValue.Ticks;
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
			switch (dataToDeserialize)
			{
				case TimeSpan _:
					return dataToDeserialize;
				case string timeSpanStr:
					// When a format is set, the value is expected in that format first.
					if (!string.IsNullOrWhiteSpace(Format) &&
						TimeSpan.TryParseExact(timeSpanStr, Format, CultureInfo.InvariantCulture, out TimeSpan exactResult))
					{
						return exactResult;
					}

					// Without a format, or when the value doesn't match it, fall back to parsing the value in any format the invariant culture accepts.
					// The constant format ("c") is always accepted.
					try
					{
						return TimeSpan.Parse(timeSpanStr, CultureInfo.InvariantCulture);
					}
					catch (Exception e)
					{
						throw new SerializationException($"Failed to parse the string value to a value of type {nameof(TimeSpan)}.", e);
					}
				case IConvertible _:
					return new TimeSpan(SerializationUtilities.ToWholeInt64(dataToDeserialize, typeof(TimeSpan)));
				default:
					throw new SerializationException($"Failed to deserialize to a value of type {nameof(TimeSpan)}.");
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return
				(objectToSerialize is TimeSpan) &&
				(definition.SupportedTypes.Contains(typeof(TimeSpan)) ||
				 definition.SupportedTypes.Contains(typeof(long)) ||
				 (PreferStringSerialization && definition.SupportedTypes.Contains(typeof(string))));
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			return
				(dataToDeserialize != null) &&
				typeof(TimeSpan).IsAssignableFrom(targetType) &&
				(dataToDeserialize is TimeSpan or string or IConvertible);
		}
	}
}
