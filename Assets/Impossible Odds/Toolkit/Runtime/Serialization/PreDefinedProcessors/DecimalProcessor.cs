using System;
using System.Globalization;

namespace ImpossibleOdds.Serialization.Processors
{
    /// <summary>
    /// A (de)serialization processor specifically for the Decimal type.
    /// </summary>
    public class DecimalProcessor : ISerializationProcessor, IDeserializationProcessor
    {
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
            // If the serialization definition supports the decimal-type, then just return already.
            // Otherwise, try to convert it to a string value.
            if (context.Definition.SupportedTypes.Contains(typeof(decimal)))
            {
                return objectToSerialize;
            }

            decimal value = (decimal)objectToSerialize;
            return value.ToString(CultureInfo.InvariantCulture);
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
                case decimal _:
                    return dataToDeserialize;
                case string dStr:
                    try
                    {
                        // Read with the invariant culture the value is written with, rather than the current culture.
                        return decimal.Parse(dStr, NumberStyles.Number, CultureInfo.InvariantCulture);
                    }
                    catch (Exception e)
                    {
                        throw new SerializationException($"Failed to parse the string value to a value of type {nameof(Decimal)}.", e);
                    }
                case IConvertible convertible:
                    try
                    {
                        return convertible.ToDecimal(CultureInfo.InvariantCulture);
                    }
                    catch (Exception e)
                    {
                        throw new SerializationException($"Failed to convert the value to a value of type {nameof(Decimal)}.", e);
                    }
                default:
                    throw new SerializationException($"Failed to deserialize to a value of type {nameof(Decimal)}.");
            }
        }

        /// <summary>
        /// Does this processor accept the object to serialize?
        /// </summary>
        public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
        {
            definition.ThrowIfNull(nameof(definition));

            return
                (objectToSerialize is decimal) &&
                (definition.SupportedTypes.Contains(typeof(decimal)) || definition.SupportedTypes.Contains(typeof(string)));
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
                typeof(decimal).IsAssignableFrom(targetType) &&
                (dataToDeserialize is decimal or string or IConvertible);
        }
    }
}