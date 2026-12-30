using System;
using System.Collections.Concurrent;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
    /// <summary>
    /// A (de)serialization processor for enum values. This includes potential alias values for the enum values.
    /// </summary>
#if UNITY_6000_5_OR_NEWER
    // Not reset when entering Play Mode without a domain reload: caches of type information, which only changes with a domain reload.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class EnumProcessor : ISerializationProcessor, IDeserializationProcessor
    {
        private static readonly ConcurrentDictionary<Type, EnumSerializationReflectionMap> EnumTypeCache = new ConcurrentDictionary<Type, EnumSerializationReflectionMap>();
        
        private static EnumSerializationReflectionMap GetEnumTypeCache(Type enumType)
        {
            enumType.ThrowIfNull(nameof(enumType));

            if (!enumType.IsEnum)
            {
                throw new ArgumentException($"Type {enumType.Name} is not an enum.", nameof(enumType));
            }

            return EnumTypeCache.GetOrAdd(enumType, _ => new EnumSerializationReflectionMap(enumType));
        }

        private string enumFormat = "G";

        public bool SupportsEnumAlias => AliasFeature != null;

        /// <summary>
        /// The enum alias feature to determine string-based representations of enum definitions.
        /// </summary>
        public IEnumAliasFeature AliasFeature { get; set; }

        public string Format
        {
            get => enumFormat;
            set
            {
                enumFormat = value switch
                {
                    null or "" => "G",
                    "G" or "g" or "F" or "f" or "D" or "d" or "X" or "x" => value,
                    _ => throw new ArgumentOutOfRangeException(nameof(value), value, $"{nameof(Format)} is expected to be one of the following values: null, \"\", 'G', 'g', 'F', 'f', 'D', 'd', 'X' or 'x'.")
                };
            }
        }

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
            Type sourceType = objectToSerialize.GetType();
            EnumSerializationReflectionMap typeCache = GetEnumTypeCache(sourceType);

            try
            {
                if (SupportsEnumAlias && typeCache.PrefersStringBasedRepresentation(AliasFeature) && context.Definition.SupportedTypes.Contains(typeof(string)))
                {
                    return typeCache.GetStringRepresentationFor(objectToSerialize as Enum, AliasFeature, Format);
                }

                // Exceptions may be triggered if the underlying value of the enum is not supported.
                return Serializer.Serialize(Convert.ChangeType(objectToSerialize, Enum.GetUnderlyingType(sourceType)), context);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                throw new SerializationException($"Failed to serialize an enum value of type {sourceType.Name} to its underlying type of {Enum.GetUnderlyingType(sourceType).Name}", e);
            }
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
            // If the data is an integral numeric value, try to convert it to a value of the enum.
            if (SerializationUtilities.IsNumericIntegralType(dataToDeserialize.GetType()) || (dataToDeserialize is Enum))
            {
                try
                {
                    return SerializationUtilities.ToEnumValue(targetType, dataToDeserialize);
                }
                catch (OverflowException e)
                {
                    throw new SerializationException($"The value {dataToDeserialize} doesn't fit in Enum {targetType.Name}, of which the underlying type is {Enum.GetUnderlyingType(targetType).Name}.", e);
                }
            }

            string strValue = (string)dataToDeserialize;

            try
            {
                return
                    SupportsEnumAlias ? GetEnumTypeCache(targetType).GetEnumValueFor(strValue, AliasFeature) : SerializationUtilities.ParseEnumName(targetType, strValue);
            }
            catch (Exception e) when ((e is ArgumentException) || (e is OverflowException))
            {
                throw new SerializationException($"Failed to deserialize the value '{strValue}' to a known value of Enum {targetType.Name}.", e);
            }
        }

        /// <summary>
        /// Does this processor accept the object to serialize?
        /// </summary>
        public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
        {
            definition.ThrowIfNull(nameof(definition));

            return (objectToSerialize != null) && objectToSerialize.GetType().IsEnum;
        }

        /// <summary>
        /// Does this processor accept the data to deserialize to the target type?
        /// </summary>
        public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
        {
            targetType.ThrowIfNull(nameof(targetType));
            definition.ThrowIfNull(nameof(definition));

            return
                targetType.IsEnum &&
                (dataToDeserialize != null) &&
                (SerializationUtilities.IsNumericIntegralType(dataToDeserialize.GetType()) || (dataToDeserialize is string) || (dataToDeserialize is Enum));
        }
    }
}