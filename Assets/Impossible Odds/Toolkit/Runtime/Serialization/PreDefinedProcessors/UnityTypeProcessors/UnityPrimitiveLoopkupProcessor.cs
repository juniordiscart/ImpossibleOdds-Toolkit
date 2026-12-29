using System;
using System.Collections;

namespace ImpossibleOdds.Serialization.Processors
{
	public abstract class UnityPrimitiveLookupProcessor<TPrimitive> : ISerializationProcessor, IDeserializationProcessor
	{
		public ILookupSerializationConfiguration Configuration { get; }
		
		/// <summary>
		/// The required keys for the collection, as defined by the type that's being handled.
		/// </summary>
		public abstract string[] Keys { get; }

		protected UnityPrimitiveLookupProcessor(ILookupSerializationConfiguration configuration)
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

			result = Serialize((TPrimitive)objectToSerialize, context);
			return true;
		}

		/// <inheritdoc />
		public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			if (!CanDeserialize(targetType, dataToDeserialize, context.Definition))
			{
				result = null;
				return false;
			}

			IDictionary lookupData = (IDictionary)dataToDeserialize;
			ThrowIfComponentIsNull(lookupData);
			result = Deserialize(lookupData);
			return true;
		}

		/// <summary>
		/// Like any other value type, a component can't hold a null value, and isn't silently replaced by 0.
		/// </summary>
		private void ThrowIfComponentIsNull(IDictionary lookupData)
		{
			foreach (string key in Keys)
			{
				if (lookupData[key] == null)
				{
					throw new SerializationException($"A value of type {typeof(TPrimitive).Name} can't be deserialized, as its component '{key}' is null.");
				}
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return objectToSerialize is TPrimitive;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			// Don't use AssignableFrom here, as it may trigger implicit conversions for certain types, e.g. Vector2 -> Vector3, ect.
			if ((typeof(TPrimitive) != targetType) || !(dataToDeserialize is IDictionary dictionaryToDeserialize))
			{
				return false;
			}

			// A loop rather than a lambda, as a lambda capturing the dictionary allocates on every call, even when the type doesn't match.
			foreach (string key in Keys)
			{
				if (!dictionaryToDeserialize.Contains(key))
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>
		/// Puts a serialized component of the value in the lookup under its key.
		/// The key and value are converted to the key and value types of the lookup, if it enforces them, e.g. a dictionary of strings.
		/// </summary>
		/// <param name="lookup">The lookup created by the configuration.</param>
		/// <param name="key">The serialized key of the component.</param>
		/// <param name="value">The serialized value of the component.</param>
		/// <param name="context">The context of the current serialization.</param>
		protected void SetEntry(IDictionary lookup, object key, object value, in SerializationContext context)
		{
			SerializationUtilities.InsertInLookup(lookup, SerializationUtilities.GetCollectionTypeInfo(lookup), key, value);
		}

		protected abstract IDictionary Serialize(TPrimitive value, in SerializationContext context);
		protected abstract TPrimitive Deserialize(IDictionary lookupData);
	}
}