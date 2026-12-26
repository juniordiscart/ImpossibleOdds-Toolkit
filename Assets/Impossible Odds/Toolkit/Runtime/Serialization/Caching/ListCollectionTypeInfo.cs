using System;
using System.Collections;
using System.Collections.Generic;

namespace ImpossibleOdds.Serialization.Caching
{
	/// <summary>
	/// Contains type information about the kist data structure, i.e. whether it restricts its values to be type restricted, and whether it is an array or not.
	/// </summary>
	public sealed class ListCollectionTypeInfo
	{
		/// <summary>
		/// Generic type info of the list.
		/// </summary>
		public readonly Type genericType;
		/// <summary>
		/// The type of the elements in the list.
		/// </summary>
		public readonly Type elementType;
		/// <summary>
		/// Is the element type constrained?
		/// </summary>
		public readonly bool isTypeConstrained;
		/// <summary>
		/// Is the list an array?
		/// </summary>
		public readonly bool isArray;

		public ListCollectionTypeInfo(IList instance)
		: this(instance.GetType())
		{ }

		public ListCollectionTypeInfo(Type collectionType)
		{
			collectionType.ThrowIfNull(nameof(collectionType));
			if (!typeof(IList).IsAssignableFrom(collectionType))
			{
				throw new ArgumentException($"{collectionType.Name} is not a {nameof(IList)}.");
			}

			genericType = SerializationUtilities.GetGenericType(collectionType, typeof(IList<>));
			elementType = (genericType != null) ? genericType.GetGenericArguments()[0] : typeof(object);
			isTypeConstrained = elementType != typeof(object);
			isArray = collectionType.IsArray;
		}

		/// <summary>
		/// Checks whether the value would pass the generic type restriction set by the collection, if any.
		/// </summary>
		/// <param name="value">The value to be checked for compatibility with the collection.</param>
		/// <returns>True if the value can be added to the collection, false otherwise.</returns>
		public bool PassesElementTypeRestriction(object value)
		{
			return !isTypeConstrained || SerializationUtilities.PassesElementTypeRestriction(value, elementType);
		}

		/// <summary>
		/// Attempts to process the value to one of a type that is compatible with the collection's underlying element type, if any.
		/// </summary>
		/// <param name="value">The value to process to a compatible value.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		/// <returns>A processed value that is compatible with the underlying type of the collection.</returns>
		/// <exception cref="SerializationException">The value can't be converted to the element type.</exception>
		public object PostProcessValue(object value, IFormatProvider formatProvider = null)
		{
			return !PassesElementTypeRestriction(value) ? SerializationUtilities.PostProcessValue(value, elementType, formatProvider) : value;
		}
	}
}