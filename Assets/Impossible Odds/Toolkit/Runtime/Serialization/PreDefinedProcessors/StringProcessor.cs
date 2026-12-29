using System;
using System.Globalization;

namespace ImpossibleOdds.Serialization.Processors
{
    public class StringProcessor : IDeserializationProcessor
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
            // The same conversion as SerializationUtilities.PostProcessValue, e.g. a number, Guid or TimeSpan to its invariant text.
            bool isConverted;
            string result;
            try
            {
                isConverted = SerializationUtilities.TryConvertToString(dataToDeserialize, CultureInfo.InvariantCulture, out result);
            }
            catch (Exception e)
            {
                throw new SerializationException($"Failed to convert the value to a value of type {nameof(String)}.", e);
            }

            if (!isConverted)
            {
                throw new SerializationException($"Failed to deserialize to a value of type {nameof(String)}.");
            }

            return result;
        }

        /// <summary>
        /// Does this processor accept the data to deserialize to the target type?
        /// </summary>
        public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
        {
            targetType.ThrowIfNull(nameof(targetType));
            definition.ThrowIfNull(nameof(definition));

            return
                typeof(string).IsAssignableFrom(targetType) &&
                SerializationUtilities.CanConvertToString(dataToDeserialize);
        }
    }
}