using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization
{
    /// <summary>
    /// Lookup-based type resolution feature object that provides the type of the attribute used to store type information in the data structure.
    /// </summary>
    public class LookupTypeResolutionFeature : ILookupTypeResolutionFeature
    {
        public LookupTypeResolutionFeature(Type typeOfTypeResolutionAttribute, object typeResolutionKey)
        {
            typeOfTypeResolutionAttribute.ThrowIfNull(nameof(typeOfTypeResolutionAttribute));
            typeResolutionKey.ThrowIfNull(nameof(typeResolutionKey));

            if (!typeof(ILookupTypeResolutionParameter).IsAssignableFrom(typeOfTypeResolutionAttribute))
            {
                throw new ArgumentException($"{nameof(LookupTypeResolutionFeature)} requires parameter {nameof(typeOfTypeResolutionAttribute)} to implement {nameof(ILookupTypeResolutionParameter)}.");
            }

            TypeResolutionAttribute = typeOfTypeResolutionAttribute;
            this.typeResolutionKey = typeResolutionKey;
        }

        private object typeResolutionKey;

        /// <inheritdoc />
        public Type TypeResolutionAttribute { get; }

        /// <summary>
        /// The key where the type information will be placed at in the look-up data structure.
        /// Changing the key while data is being (de)serialized with this feature can have unexpected results.
        /// </summary>
        public object TypeResolutionKey
        {
            get => typeResolutionKey;
            set
            {
                value.ThrowIfNull(nameof(value));
                typeResolutionKey = value;
            }
        }

        /// <inheritdoc />
        public Type FindTypeInSourceData(Type targetType, IDictionary sourceData, in SerializationContext context)
        {
            targetType.ThrowIfNull(nameof(targetType));
            sourceData.ThrowIfNull(nameof(sourceData));

            DictionaryCollectionTypeInfo sourceCollectionInfo = SerializationUtilities.GetCollectionTypeInfo(sourceData);
            ITypeResolutionParameter[] typeResolutionParameters = SerializationUtilities.GetTypeMap(targetType).GetTypeResolutionParameters(TypeResolutionAttribute);

            Type resolvedType = targetType;

            foreach (ILookupTypeResolutionParameter typeResolutionParameter in typeResolutionParameters)
            {
                // If we're considering the same type again, or the type would be a step backwards, then don't bother checking further.
                if ((typeResolutionParameter.Target == resolvedType) ||
                    resolvedType.IsSubclassOf(typeResolutionParameter.Target) ||
                    !targetType.IsAssignableFrom(typeResolutionParameter.Target))
                {
                    continue;
                }

                // Process the key
                object processedKey = typeResolutionParameter.KeyOverride ?? TypeResolutionKey;
                processedKey = sourceCollectionInfo.PostProcessKey(Serializer.Serialize(processedKey, context), context.Definition.FormatProvider);

                // Check that the key exists in the source data.
                if (!sourceData.Contains(processedKey) || (sourceData[processedKey] == null))
                {
                    continue;
                }

                // Process the value on the attribute and try to match it with the entry in the source data.
                object processedValue = typeResolutionParameter.Value ?? typeResolutionParameter.Target.Name;
                processedValue = sourceCollectionInfo.PostProcessValue(Serializer.Serialize(processedValue, context), context.Definition.FormatProvider);

                if (!Equals(sourceData[processedKey], processedValue))
                {
                    continue;
                }

                resolvedType = typeResolutionParameter.Target;
            }

            // If a different type was found other than the original, then attempt to search further.
            if (targetType != resolvedType)
            {
                resolvedType = FindTypeInSourceData(resolvedType, sourceData, context);
            }

            return resolvedType;
        }

        /// <inheritdoc />
        public void InsertTypeInData(Type sourceType, IDictionary serializedData, in SerializationContext context)
        {
            sourceType.ThrowIfNull(nameof(sourceType));
            serializedData.ThrowIfNull(nameof(serializedData));

            DictionaryCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(serializedData);
            ITypeResolutionParameter[] typeResolutionParameters = SerializationUtilities.GetTypeMap(sourceType).GetTypeResolutionParameters(TypeResolutionAttribute);

            // Most types don't define any type information, so don't create anything for them.
            if (typeResolutionParameters.Length == 0)
            {
                return;
            }

            Dictionary<object, Type> insertedTypeInfo = new Dictionary<object, Type>(typeResolutionParameters.Length);

            foreach (ILookupTypeResolutionParameter typeResolutionParameter in typeResolutionParameters)
            {
                if (!typeResolutionParameter.Target.IsAssignableFrom(sourceType))
                {
                    continue;
                }

                object typeKey = typeResolutionParameter.KeyOverride ?? TypeResolutionKey;
                typeKey = Serializer.Serialize(typeKey, context);

                // If the information was already present before this function added the type information,
                // then the type information is assumed to be part of the object's serialized data already and won't be modified.
                // If it was added by this function, then it should check that the type information of the most closely related type is used.
                if ((!insertedTypeInfo.ContainsKey(typeKey) && serializedData.Contains(typeKey)) ||
                    insertedTypeInfo.ContainsKey(typeKey) && !insertedTypeInfo[typeKey].IsAssignableFrom(typeResolutionParameter.Target))
                {
                    continue;
                }

                object typeValue = typeResolutionParameter.Value ?? typeResolutionParameter.Target.Name;
                typeValue = Serializer.Serialize(typeValue, context);
                SerializationUtilities.InsertInLookup(serializedData, collectionInfo, typeKey, typeValue, context.Definition.FormatProvider);
                insertedTypeInfo[typeKey] = typeResolutionParameter.Target;
            }
        }
    }

    /// <inheritdoc />
    public class LookupTypeResolutionFeature<TTypeResolution> : LookupTypeResolutionFeature
    where TTypeResolution : ITypeResolutionParameter
    {
        public LookupTypeResolutionFeature(object typeResolutionKey)
            : base(typeof(TTypeResolution), typeResolutionKey)
        { }
    }
}
