using System;
using System.Globalization;

namespace ImpossibleOdds.Serialization.Processors
{
    /// <summary>
    /// A (de)serialization processor specifically to process DateTime values.
    /// </summary>
    public class DateTimeProcessor : ISerializationProcessor, IDeserializationProcessor
    {
        /// <summary>
        /// Serialize DateTime structs as a string, rather than a long integer.
        /// </summary>
        public bool PreferStringSerialization { get; set; } = true;

        /// <summary>
        /// The format used for DateTime string representation during serialization.
        /// When empty, the ISO 8601 round-trip format ("o") is used, which keeps the full precision and the kind of the value.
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
            // If the serialization definition supports the DateTime-type, then just return already.
            // Otherwise, try to convert it to a string value.
            if (context.Definition.SupportedTypes.Contains(typeof(DateTime)))
            {
                return objectToSerialize;
            }

            DateTime dtValue = (DateTime)objectToSerialize;

            if (PreferStringSerialization && context.Definition.SupportedTypes.Contains(typeof(string)))
            {
                return
                    string.IsNullOrWhiteSpace(Format) ? dtValue.ToString("o", CultureInfo.InvariantCulture) : dtValue.ToString(Format);
            }

            return dtValue.Ticks;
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
                case DateTime _:
                    return dataToDeserialize;
                case string dateTimeStr:
                    try
                    {
                        return
                            // The round-trip style restores the kind of ISO 8601 values. Values in other formats are read as before.
                            string.IsNullOrWhiteSpace(Format) ? DateTime.Parse(dateTimeStr, context.Definition.FormatProvider, DateTimeStyles.RoundtripKind) : DateTime.ParseExact(dateTimeStr, Format, CultureInfo.InvariantCulture);
                    }
                    catch (Exception e)
                    {
                        throw new SerializationException($"Failed to parse the string value to a value of type {nameof(DateTime)}.", e);
                    }
                case IConvertible convertible:
                    try
                    {
                        long ticks = Convert.ToInt64(convertible);
                        return new DateTime(ticks);
                    }
                    catch (Exception e)
                    {
                        throw new SerializationException($"Failed to convert the value to a value of type {nameof(DateTime)}.", e);
                    }
                default:
                    throw new SerializationException($"Failed to deserialize to a value of type {nameof(DateTime)}.");
            }
        }

        /// <summary>
        /// Does this processor accept the object to serialize?
        /// </summary>
        public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
        {
            definition.ThrowIfNull(nameof(definition));

            return
                (objectToSerialize is DateTime) &&
                (definition.SupportedTypes.Contains(typeof(DateTime)) ||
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
                typeof(DateTime).IsAssignableFrom(targetType) &&
                (dataToDeserialize is DateTime or string or IConvertible);
        }
    }
}