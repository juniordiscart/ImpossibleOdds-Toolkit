using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization
{
    /// <summary>
    /// Index-based type resolution feature object that provides the type of the attribute used to store type information in the data structure.
    /// </summary>
    public class SequenceTypeResolutionFeature : ISequenceTypeResolutionFeature
    {
        public SequenceTypeResolutionFeature(Type typeOfTypeResolutionAttribute, int typeResolutionIndex)
        {
            typeOfTypeResolutionAttribute.ThrowIfNull(nameof(typeOfTypeResolutionAttribute));

            if (!typeof(ISequenceTypeResolutionParameter).IsAssignableFrom(typeOfTypeResolutionAttribute))
            {
                throw new ArgumentException($"{nameof(SequenceTypeResolutionFeature)} requires parameter {nameof(typeOfTypeResolutionAttribute)} to implement {nameof(ISequenceTypeResolutionParameter)}.");
            }

            // Negative values are reserved: an index override of -1 means that the index of this feature is used.
            if (typeResolutionIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(typeResolutionIndex), typeResolutionIndex, "The index at which type information is stored can't be negative.");
            }

            TypeResolutionAttribute = typeOfTypeResolutionAttribute;
            TypeResolutionIndex = typeResolutionIndex;
        }

        /// <inheritdoc />
        public Type TypeResolutionAttribute { get; }

        /// <inheritdoc />
        public int TypeResolutionIndex { get; }

        /// <inheritdoc />
        public Type FindTypeInSourceData(Type targetType, IList sourceData, in SerializationContext context)
        {
            targetType.ThrowIfNull(nameof(targetType));
            sourceData.ThrowIfNull(nameof(sourceData));

            ListCollectionTypeInfo sourceCollectionInfo = SerializationUtilities.GetCollectionTypeInfo(sourceData);
            ITypeResolutionParameter[] typeResolutionParameters = SerializationUtilities.GetTypeMap(targetType).GetTypeResolutionParameters(TypeResolutionAttribute);

            Type resolvedType = targetType;
            foreach (ITypeResolutionParameter parameter in typeResolutionParameters)
            {
                if (!(parameter is ISequenceTypeResolutionParameter typeResolutionParameter))
                {
                    continue;
                }

                // If we're considering the same type again, or the type would be a step backwards, then don't bother checking further.
                if ((typeResolutionParameter.Target == resolvedType) ||
                    resolvedType.IsSubclassOf(typeResolutionParameter.Target) ||
                    !targetType.IsAssignableFrom(typeResolutionParameter.Target))
                {
                    continue;
                }

                int index = (typeResolutionParameter.IndexOverride < 0) ? TypeResolutionIndex : typeResolutionParameter.IndexOverride;

                // Check that the index is valid in the source data.
                if ((index >= sourceData.Count) || (sourceData[index] == null))
                {
                    continue;
                }

                // Process the value on the attribute and try to match it with the entry in the source data.
                object processedValue = typeResolutionParameter.Value ?? typeResolutionParameter.Target.Name;
                processedValue = sourceCollectionInfo.PostProcessValue(Serializer.Serialize(processedValue, context));

                if (!Equals(sourceData[index], processedValue))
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
        public void InsertTypeInData(Type sourceType, IList serializedData, in SerializationContext context)
        {
            sourceType.ThrowIfNull(nameof(sourceType));
            serializedData.ThrowIfNull(nameof(serializedData));

            ListCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(serializedData);
            ITypeResolutionParameter[] typeResolutionParameters = SerializationUtilities.GetTypeMap(sourceType).GetTypeResolutionParameters(TypeResolutionAttribute);

            // Most types don't define any type information, so don't create anything for them.
            if (typeResolutionParameters.Length == 0)
            {
                return;
            }

            Dictionary<int, Type> insertedTypeInfo = new Dictionary<int, Type>();

            foreach (ITypeResolutionParameter parameter in typeResolutionParameters)
            {
                if (!(parameter is ISequenceTypeResolutionParameter typeResolutionParameter) || !typeResolutionParameter.Target.IsAssignableFrom(sourceType))
                {
                    continue;
                }

                int index = (typeResolutionParameter.IndexOverride < 0) ? TypeResolutionIndex : typeResolutionParameter.IndexOverride;

                // If the information was already present before this function added the type information,
                // then the type information is assumed to be part of the object's serialized data already and won't be modified.
                // If it was added by this function, then it should check that the type information of the most closely related type is used.
                // An index past the end of the data holds nothing yet: the data is grown to it when the type information is inserted.
                if ((!insertedTypeInfo.ContainsKey(index) && (index < serializedData.Count) && (serializedData[index] != null)) ||
                    (insertedTypeInfo.ContainsKey(index) && !insertedTypeInfo[index].IsAssignableFrom(typeResolutionParameter.Target)))
                {
                    continue;
                }

                object typeValue = typeResolutionParameter.Value ?? typeResolutionParameter.Target.Name;
                typeValue = Serializer.Serialize(typeValue, context);
                SerializationUtilities.InsertInList(serializedData, collectionInfo, index, typeValue);
                insertedTypeInfo[index] = typeResolutionParameter.Target;
            }
        }
    }

    /// <inheritdoc />
    public class SequenceTypeResolutionFeature<TTypeResolution> : SequenceTypeResolutionFeature
    where TTypeResolution : ISequenceTypeResolutionParameter
    {
        public SequenceTypeResolutionFeature(int typeResolutionIndex)
            : base(typeof(TTypeResolution), typeResolutionIndex)
        { }
    }
}
