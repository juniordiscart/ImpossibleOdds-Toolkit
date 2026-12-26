using System;
using System.Collections;
using System.Collections.Generic;

namespace ImpossibleOdds.Serialization.Caching
{
	/// <summary>
	/// Contains type information about the dictionary data structure, e.g. whether it restricts its key and/or value to be type restricted.
	/// </summary>
	public readonly struct DictionaryCollectionTypeInfo
	{
		/// <summary>
		/// Generic type of the dictionary data structure.
		/// </summary>
		public readonly Type genericType;
		/// <summary>
		/// The types of the key and value in the dictionary data structure.
		/// </summary>
		public readonly Type[] genericParams;
		/// <summary>
		/// The type of keys.
		/// </summary>
		public readonly Type keyType;
		/// <summary>
		/// The type of the values.
		/// </summary>
		public readonly Type valueType;
		/// <summary>
		/// Is the key type constrained?
		/// </summary>
		public readonly bool isKeyTypeConstrained;
		/// <summary>
		/// Is the value type constrained?
		/// </summary>
		public readonly bool isValueTypeConstrained;

		public DictionaryCollectionTypeInfo(IDictionary instance)
		: this(instance.GetType())
		{ }

		public DictionaryCollectionTypeInfo(Type collectionType)
		{
			collectionType.ThrowIfNull(nameof(collectionType));
			if (!typeof(IDictionary).IsAssignableFrom(collectionType))
			{
				throw new ArgumentException($"{collectionType.Name} is not a {nameof(IDictionary)}.");
			}

			genericType = SerializationUtilities.GetGenericType(collectionType, typeof(IDictionary<,>));
			genericParams = genericType?.GetGenericArguments();
			keyType = (genericParams != null) ? genericParams[0] : typeof(object);
			valueType = (genericParams != null) ? genericParams[1] : typeof(object);
			isKeyTypeConstrained = (genericParams != null) && (keyType != typeof(object));
			isValueTypeConstrained = (genericParams != null) && (valueType != typeof(object));
		}

		public bool PassesKeyTypeRestriction(object key)
		{
			return !isKeyTypeConstrained || SerializationUtilities.PassesElementTypeRestriction(key, keyType);
		}

		public bool PassesValueTypeRestriction(object value)
		{
			return !isValueTypeConstrained || SerializationUtilities.PassesElementTypeRestriction(value, valueType);
		}

		/// <summary>
		/// Attempts to process the key to one of a type that is compatible with the dictionary's key type, if any.
		/// </summary>
		/// <param name="key">The key to process to a compatible key.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		/// <returns>A processed key that is compatible with the key type of the dictionary.</returns>
		/// <exception cref="SerializationException">The key can't be converted to the key type.</exception>
		public object PostProcessKey(object key, IFormatProvider formatProvider = null)
		{
			return !PassesKeyTypeRestriction(key) ? SerializationUtilities.PostProcessValue(key, keyType, formatProvider) : key;
		}

		/// <summary>
		/// Attempts to process the value to one of a type that is compatible with the dictionary's value type, if any.
		/// </summary>
		/// <param name="value">The value to process to a compatible value.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		/// <returns>A processed value that is compatible with the value type of the dictionary.</returns>
		/// <exception cref="SerializationException">The value can't be converted to the value type.</exception>
		public object PostProcessValue(object value, IFormatProvider formatProvider = null)
		{
			return !PassesValueTypeRestriction(value) ? SerializationUtilities.PostProcessValue(value, valueType, formatProvider) : value;
		}
	}
}