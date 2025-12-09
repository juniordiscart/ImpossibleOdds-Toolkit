using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
    public class AnonymousTypeObjectProcessor : ISerializationProcessor
    {
        private ILookupSerializationDefinition definition;
        private readonly IParallelProcessingSupport parallelProcessingSupport = null;
        
        public ILookupSerializationDefinition Definition => definition;
        public bool SupportsParallelProcessing => parallelProcessingSupport != null;
        public IParallelProcessingSupport ParallelProcessingDefinition => parallelProcessingSupport;
        
        ISerializationDefinition IProcessor.Definition => Definition;
        
        public AnonymousTypeObjectProcessor(ILookupSerializationDefinition definition)
        {
            definition.ThrowIfNull(nameof(definition));
            this.definition = definition;
        }
        
        public bool Serialize(object objectToSerialize, out object serializedResult)
        {
            if ((objectToSerialize == null) || !SerializationUtilities.IsAnonymousType(objectToSerialize.GetType()))
            {
                serializedResult = null;
                return false;
            }
            
            Type type = objectToSerialize.GetType();
            PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            IDictionary processedValues = definition.CreateLookupInstance(properties.Length);
            LookupCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(processedValues);
            object parallelLock = null;
            
            if (SupportsParallelProcessing && ParallelProcessingDefinition.Enabled && (properties.Length > 1))
            {
                parallelLock = new object();
                Parallel.ForEach(properties, SerializeMember);
            }
            else
            {
                foreach (PropertyInfo key in properties)
                {
                    SerializeMember(key);
                }
            }

            serializedResult = processedValues;
            return true;
            
            void SerializeMember(PropertyInfo property)
            {
                object processedKey = Serializer.Serialize(property.Name, definition);
                object processedValue = Serializer.Serialize(property.GetGetMethod().Invoke(objectToSerialize, null), definition);

                if (parallelLock != null)
                {
                    lock (parallelLock) SerializationUtilities.InsertInLookup(processedValues, collectionInfo, processedKey, processedValue);
                }
                else
                {
                    SerializationUtilities.InsertInLookup(processedValues, collectionInfo, processedKey, processedValue);
                }
            }
        }
    }
}

