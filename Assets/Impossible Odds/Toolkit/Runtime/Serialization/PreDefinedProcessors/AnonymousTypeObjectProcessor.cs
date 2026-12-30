using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A serialization processor that serializes instances of anonymous types, e.g. new { id = 5, name = "Foo" },
	/// to a dictionary-like data structure, with the property names as keys.
	/// This is for serialization only: anonymous types can't be deserialized into. Deserialize the data to a dictionary or custom object instead.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: caches of type information, which only changes with a domain reload.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class AnonymousTypeObjectProcessor : ISerializationProcessor
	{
		private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertyCache = new ConcurrentDictionary<Type, PropertyInfo[]>();

		public bool ParallelProcessingEnabled => ParallelProcessingFeature is { Enabled: true };

		public IParallelProcessingFeature ParallelProcessingFeature { get; set; }

		/// <summary>
		/// Decides whether properties with a null value are written or left out, using its default handling. Without it, null values are written.
		/// </summary>
		public INullValueHandlingFeature NullValueHandlingFeature { get; set; }

		public ILookupSerializationConfiguration Configuration { get; }

		private bool IgnoresNullValues => NullValueHandlingFeature is { DefaultHandling: NullValueHandling.Ignore };

		public AnonymousTypeObjectProcessor(ILookupSerializationConfiguration configuration)
		{
			configuration.ThrowIfNull(nameof(configuration));
			Configuration = configuration;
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
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));
			return (objectToSerialize != null) && SerializationUtilities.IsAnonymousType(objectToSerialize.GetType());
		}

		/// <summary>
		/// Serialize the object, which this processor accepts.
		/// </summary>
		protected virtual object Serialize(object objectToSerialize, in SerializationContext context)
		{
			PropertyInfo[] properties = PropertyCache.GetOrAdd(objectToSerialize.GetType(), type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance));
			IDictionary targetLookup = Configuration.CreateLookupInstance(properties.Length);
			DictionaryCollectionTypeInfo collectionInfo = SerializationUtilities.GetCollectionTypeInfo(targetLookup);

			if (ParallelProcessingFeature.ShouldProcessInParallel(context, properties.Length))
			{
				SerializeInParallel(objectToSerialize, properties, targetLookup, collectionInfo, context);
			}
			else
			{
				bool ignoreNullValues = IgnoresNullValues;
				foreach (PropertyInfo property in properties)
				{
					object value = property.GetValue(objectToSerialize);
					if ((value == null) && ignoreNullValues)
					{
						continue;
					}

					object processedKey = Serializer.Serialize(property.Name, context);
					object processedValue = Serializer.Serialize(value, context);
					SerializationUtilities.InsertInLookup(targetLookup, collectionInfo, processedKey, processedValue);
				}
			}

			return targetLookup;
		}

		/// <summary>
		/// Processes the properties into slots first, and inserts them in order afterwards, so that no locking is needed.
		/// Kept in a method of its own, so that processing sequentially doesn't allocate the closure of its lambda.
		/// </summary>
		private void SerializeInParallel(object source, PropertyInfo[] properties, IDictionary targetLookup, DictionaryCollectionTypeInfo collectionInfo, in SerializationContext context)
		{
			bool ignoreNullValues = IgnoresNullValues;
			object[] keys = new object[properties.Length];
			object[] values = new object[properties.Length];
			bool[] skipped = new bool[properties.Length];
			ParallelProcessingFeature.ProcessIndices(context, properties.Length, (index, workerContext) =>
			{
				object value = properties[index].GetValue(source);
				skipped[index] = (value == null) && ignoreNullValues;
				if (!skipped[index])
				{
					keys[index] = Serializer.Serialize(properties[index].Name, workerContext);
					values[index] = Serializer.Serialize(value, workerContext);
				}
			});

			for (int index = 0; index < properties.Length; ++index)
			{
				if (!skipped[index])
				{
					SerializationUtilities.InsertInLookup(targetLookup, collectionInfo, keys[index], values[index]);
				}
			}
		}
	}
}
