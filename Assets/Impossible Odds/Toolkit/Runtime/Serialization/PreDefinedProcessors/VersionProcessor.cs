using System;

namespace ImpossibleOdds.Serialization.Processors
{
    /// <summary>
    /// A (de)serialization processor for Version values. When the serialization definition doesn't support Version values directly,
    /// they are converted to a string with all the components they define, so that they deserialize to an equal value.
    /// </summary>
    public class VersionProcessor : ISerializationProcessor, IDeserializationProcessor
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
            return context.Definition.SupportedTypes.Contains(typeof(Version)) ? objectToSerialize : ((Version)objectToSerialize).ToString();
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
                case Version _:
                    return dataToDeserialize;
                case string vStr:
                    try
                    {
                        return Version.Parse(vStr);
                    }
                    catch (Exception e)
                    {
                        throw new SerializationException($"Failed to parse the string value to a value of type {nameof(Version)}.", e);
                    }
                default:
                    throw new SerializationException($"Failed to deserialize to a value of type {nameof(Version)}.");
            }
        }

        /// <summary>
        /// Does this processor accept the object to serialize?
        /// </summary>
        public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
        {
            definition.ThrowIfNull(nameof(definition));

            return
                (objectToSerialize is Version) &&
                (definition.SupportedTypes.Contains(typeof(Version)) || definition.SupportedTypes.Contains(typeof(string)));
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
                typeof(Version).IsAssignableFrom(targetType) &&
                (dataToDeserialize is Version or string);
        }
    }
}