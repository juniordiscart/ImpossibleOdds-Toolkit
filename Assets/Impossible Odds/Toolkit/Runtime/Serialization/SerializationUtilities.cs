using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;
using ImpossibleOdds.ReflectionCaching;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization
{
	public static class SerializationUtilities
	{
		private static readonly ConcurrentDictionary<Type, object> DefaultValueCache = new ConcurrentDictionary<Type, object>();
		private static readonly ConcurrentDictionary<Type, DictionaryCollectionTypeInfo> LookupTypeInfoCache = new ConcurrentDictionary<Type, DictionaryCollectionTypeInfo>();
		private static readonly ConcurrentDictionary<Type, ListCollectionTypeInfo> SequenceTypeInfoCache = new ConcurrentDictionary<Type, ListCollectionTypeInfo>();
		private static readonly ConcurrentDictionary<Type, ISerializationReflectionMap> TypeMapCache = new ConcurrentDictionary<Type, ISerializationReflectionMap>();
		private static readonly HashSet<Type> IntegralTypes = new HashSet<Type>() { typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(char) };

		/// <summary>
		/// Invoked when the serialization caches are cleared, so that serializers can clear their own caches derived from them.
		/// </summary>
		public static event Action CachesCleared;

		/// <summary>
		/// Test whether a type is truly nullable.
		/// </summary>
		/// <param name="type">Type to test.</param>
		/// <returns>True if the type is nullable, false otherwise.</returns>
		public static bool IsNullableType(Type type)
		{
			type.ThrowIfNull(nameof(type));
			return !type.IsValueType || (Nullable.GetUnderlyingType(type) != null);
		}

		/// <summary>
		/// Checks whether the provided type is a known numeric integral type.
		/// </summary>
		/// <param name="type">The type to be checked.</param>
		/// <returns>True if the type was found to a numeric integral type, false otherwise.</returns>
		public static bool IsNumericIntegralType(Type type)
		{
			type.ThrowIfNull(nameof(type));
			return IntegralTypes.Contains(type);
		}

		/// <summary>
		/// Checks whether the given type is assignable to its generic counterpart.
		/// </summary>
		/// <param name="givenType">The type to be tested.</param>
		/// <param name="genericTypeDefinition">The generic type to be tested against.</param>
		public static bool IsAssignableToGenericType(Type givenType, Type genericTypeDefinition)
		{
			return GetGenericType(givenType, genericTypeDefinition) != null;
		}

		/// <summary>
		/// Finds the generic type, implemented or inherited by the given type, that matches the given generic type definition.
		/// When the given type implements the generic interface more than once, e.g. for different type arguments, any one of them is returned.
		/// </summary>
		/// <param name="givenType">The type to get the generic variant of.</param>
		/// <param name="genericTypeDefinition">The generic type definition to find, either an interface or a class.</param>
		/// <returns>The matching generic type, or null if none could be found.</returns>
		public static Type GetGenericType(Type givenType, Type genericTypeDefinition)
		{
			givenType.ThrowIfNull(nameof(givenType));
			genericTypeDefinition.ThrowIfNull(nameof(genericTypeDefinition));

			if (!genericTypeDefinition.IsGenericTypeDefinition)
			{
				throw new ArgumentException($"Parameter {nameof(genericTypeDefinition)} with value {genericTypeDefinition.Name} is not a generic type definition.");
			}

			if (IsGenericTypeOf(givenType, genericTypeDefinition))
			{
				return givenType;
			}

			if (genericTypeDefinition.IsInterface)
			{
				// The interfaces of a type include those inherited from its base types and interfaces, so a single pass suffices.
				foreach (Type interfaceType in givenType.GetInterfaces())
				{
					if (IsGenericTypeOf(interfaceType, genericTypeDefinition))
					{
						return interfaceType;
					}
				}
			}
			else
			{
				for (Type baseType = givenType.BaseType; baseType != null; baseType = baseType.BaseType)
				{
					if (IsGenericTypeOf(baseType, genericTypeDefinition))
					{
						return baseType;
					}
				}
			}

			return null;
		}

		private static bool IsGenericTypeOf(Type type, Type genericTypeDefinition)
		{
			return type.IsGenericType && (type.GetGenericTypeDefinition() == genericTypeDefinition);
		}

		/// <summary>
		/// Gets The default value for a type.
		/// For value types, the same boxed instance is returned on every call: copy it before changing it, e.g. through reflection.
		/// </summary>
		/// <param name="type">The type for which to retrieve the default value.</param>
		/// <returns>The default value for the type. This will be null for non-value types and nullable types.</returns>
		public static object GetDefaultValue(Type type)
		{
			type.ThrowIfNull(nameof(type));
			return type.IsValueType ? DefaultValueCache.GetOrAdd(type, (valueType) => Activator.CreateInstance(valueType)) : null;
		}

		/// <summary>
		/// Creates a new instance of the requested type, to be filled in with data.
		/// Reference types are created uninitialized: none of their constructors and field initializers run.
		/// Value types are created with their parameterless constructor, if they define one, and are the default value otherwise.
		/// A nullable type gives null.
		/// </summary>
		/// <param name="instanceType">The type to create an instance of.</param>
		/// <returns>Instance of the requested type.</returns>
		/// <exception cref="SerializationException">No instance can be created of the requested type.</exception>
		public static object CreateInstance(Type instanceType)
		{
			instanceType.ThrowIfNull(nameof(instanceType));

			if (instanceType.IsInterface)
			{
				throw new SerializationException($"Cannot create instance of type {instanceType.Name} because it is an interface.");
			}

			if (instanceType.IsAbstract)
			{
				throw new SerializationException($"Cannot create instance of type {instanceType.Name} because it is abstract.");
			}

			if (instanceType.ContainsGenericParameters)
			{
				throw new SerializationException($"Cannot create instance of type {instanceType.Name} because it has open generic parameters.");
			}

			if (instanceType.IsArray || (instanceType == typeof(string)))
			{
				throw new SerializationException($"Cannot create instance of type {instanceType.Name} because its size is fixed when it is created.");
			}

			return instanceType.IsValueType ? Activator.CreateInstance(instanceType, true) : FormatterServices.GetUninitializedObject(instanceType);
		}

		/// <summary>
		/// Explicitly converts a value to a certain type. A value may have been processed by a processor, but may still need a final conversion to the final type.
		/// </summary>
		/// <param name="value">The value to be converted to the target type.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		/// <typeparam name="TTarget">The target type to which the object should be converted.</typeparam>
		/// <returns>An instance of the objected in the target type.</returns>
		/// <exception cref="SerializationException">The value can't be converted to the target type.</exception>
		public static TTarget PostProcessValue<TTarget>(object value, IFormatProvider formatProvider = null)
		{
			return (TTarget)PostProcessValue(value, typeof(TTarget), formatProvider);
		}

		/// <summary>
		/// Explicitly converts a value to a certain type. A value may have been processed by a processor, but may still need a final conversion to the final type.
		/// Nullable target types convert to their underlying type, enums accept integral values and names, any value converts to a string,
		/// and other targets need both the value and target type to implement <see cref="IConvertible"/>.
		/// </summary>
		/// <param name="value">The value to be converted to the target type.</param>
		/// <param name="targetType">The target type to which the object should be converted.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		/// <returns>An instance of the objected in the target type.</returns>
		/// <exception cref="SerializationException">The value can't be converted to the target type.</exception>
		public static object PostProcessValue(object value, Type targetType, IFormatProvider formatProvider = null)
		{
			targetType.ThrowIfNull(nameof(targetType));

			// A boxed value of the underlying type also passes for a nullable target type.
			if ((value == null) || targetType.IsInstanceOfType(value))
			{
				return value;
			}

			formatProvider ??= CultureInfo.InvariantCulture;
			Type conversionType = Nullable.GetUnderlyingType(targetType) ?? targetType;

			try
			{
				if (conversionType.IsEnum)
				{
					if (value is string name)
					{
						// Accepts both names and numbers in text.
						return Enum.Parse(conversionType, name);
					}

					if (IsNumericIntegralType(value.GetType()) || (value is Enum))
					{
						return Enum.ToObject(conversionType, value);
					}
				}
				else if (conversionType == typeof(string))
				{
					switch (value)
					{
						case IConvertible convertible:
							return convertible.ToString(formatProvider);
						case IFormattable formattable:
							return formattable.ToString(null, formatProvider);
						default:
							return value.ToString();
					}
				}
				else if ((value is IConvertible) && typeof(IConvertible).IsAssignableFrom(conversionType))
				{
					return Convert.ChangeType(value, conversionType, formatProvider);
				}
			}
			catch (Exception e) when ((e is InvalidCastException) || (e is FormatException) || (e is OverflowException) || (e is ArgumentException))
			{
				throw new SerializationException($"Failed to convert the value of type {value.GetType().Name} to type {targetType.Name}.", e);
			}

			throw new SerializationException($"No conversion exists from a value of type {value.GetType().Name} to type {targetType.Name}.");
		}

		/// <summary>
		/// Checks whether the given value can be assigned to the given type and checks whether the type is nullable.
		/// </summary>
		/// <param name="value">The value to test against the type.</param>
		/// <param name="elementType">The type to check against.</param>
		/// <returns>True if the value can be assigned, false otherwise.</returns>
		public static bool PassesElementTypeRestriction(object value, Type elementType)
		{
			return
				((value == null) && IsNullableType(elementType)) ||
				((value != null) && elementType.IsInstanceOfType(value));
		}

		/// <summary>
		/// Insert a value in the list at the defined index.
		/// Depending on the type of the list, it may alter its size to insert the value at the requested index.
		/// The value will be processed to a compatible element type if the collection enforces one.
		/// </summary>
		/// <param name="list">The list into which the value should be inserted.</param>
		/// <param name="listInfo">Type information about the list.</param>
		/// <param name="index">Index at which the value should be inserted.</param>
		/// <param name="value">The value to be inserted.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		public static void InsertInList(IList list, ListCollectionTypeInfo listInfo, int index, object value, IFormatProvider formatProvider = null)
		{
			list.ThrowIfNull(nameof(list));
			listInfo.ThrowIfNull(nameof(listInfo));

			if (index < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(index), index, "The index can't be negative.");
			}

			if (list.IsReadOnly)
			{
				throw new SerializationException($"The list of type {list.GetType().Name} is read-only. No elements can be inserted.");
			}

			// Arrays have a fixed size, and are handled here as well.
			if ((index >= list.Count) && list.IsFixedSize)
			{
				throw new SerializationException($"The list of type {list.GetType().Name} has a fixed size ({list.Count}). An element was requested to be inserted at index {index}.");
			}

			value = listInfo.PostProcessValue(value, formatProvider);

			// Grow the list until the value can be added at the end.
			if (index > list.Count)
			{
				object defaultValue = GetDefaultValue(listInfo.elementType);
				do
				{
					list.Add(defaultValue);
				}
				while (index > list.Count);
			}

			if (index == list.Count)
			{
				list.Add(value);
			}
			else
			{
				list[index] = value;
			}
		}

		/// <summary>
		/// Insert a key and value in the dictionary structure.
		/// The key and value will be processed to a compatible key or value type if the collection enforces those.
		/// A value already present for the (processed) key is overwritten.
		/// </summary>
		/// <param name="dictionary">The dictionary into which the key and value should be inserted.</param>
		/// <param name="dictionaryInfo">Type information about the dictionary.</param>
		/// <param name="key">The key for the value that will be inserted.</param>
		/// <param name="value">The value that will be inserted, associated with the key.</param>
		/// <param name="formatProvider">The format provider for culture-dependent conversions. The invariant culture is used when null.</param>
		public static void InsertInLookup(IDictionary dictionary, DictionaryCollectionTypeInfo dictionaryInfo, object key, object value, IFormatProvider formatProvider = null)
		{
			dictionary.ThrowIfNull(nameof(dictionary));

			if (dictionary.IsReadOnly)
			{
				throw new SerializationException($"The dictionary of type {dictionary.GetType().Name} is read-only. No elements can be inserted.");
			}

			key = dictionaryInfo.PostProcessKey(key, formatProvider);
			if (key == null)
			{
				throw new SerializationException($"The dictionary of type {dictionary.GetType().Name} can't hold a null key.");
			}

			// A fixed-size dictionary can still replace the value of a key it already holds.
			if (dictionary.IsFixedSize && !dictionary.Contains(key))
			{
				throw new SerializationException($"The dictionary of type {dictionary.GetType().Name} has a fixed size. The key {key} can't be added.");
			}

			dictionary[key] = dictionaryInfo.PostProcessValue(value, formatProvider);
		}

		/// <summary>
		/// Get additional information about the collection's type, i.e. whether it is constraint by generic parameters.
		/// </summary>
		/// <param name="instance">The instance for which to fetch additional information.</param>
		/// <returns>Information about the collection's type.</returns>
		public static DictionaryCollectionTypeInfo GetCollectionTypeInfo(IDictionary instance)
		{
			instance.ThrowIfNull(nameof(instance));
			return LookupTypeInfoCache.GetOrAdd(instance.GetType(), (type) => new DictionaryCollectionTypeInfo(type));
		}

		/// <summary>
		/// Get additional information about the collection's type, i.e. whether it is constraint by generic parameters.
		/// </summary>
		/// <param name="instance">The instance for which to fetch additional information.</param>
		/// <returns>Information about the collection's type.</returns>
		public static ListCollectionTypeInfo GetCollectionTypeInfo(IList instance)
		{
			instance.ThrowIfNull(nameof(instance));
			return SequenceTypeInfoCache.GetOrAdd(instance.GetType(), (type) => new ListCollectionTypeInfo(type));
		}

		/// <summary>
		/// Copies the entries of the dictionary to an array, in its enumeration order.
		/// Generic dictionaries enumerate as key-value pairs when cast as a sequence, so the dictionary's own enumerator is used.
		/// </summary>
		/// <param name="dictionary">The dictionary to copy the entries of.</param>
		/// <returns>The entries of the dictionary.</returns>
		public static DictionaryEntry[] GetEntries(IDictionary dictionary)
		{
			dictionary.ThrowIfNull(nameof(dictionary));

			DictionaryEntry[] entries = new DictionaryEntry[dictionary.Count];
			int index = 0;
			foreach (DictionaryEntry entry in dictionary)
			{
				entries[index++] = entry;
			}

			return entries;
		}

		/// <summary>
		/// Retrieve the cached information about a type.
		/// </summary>
		/// <param name="target">The type for which to retrieve the cached information.</param>
		/// <returns>The type cache associated with the given type.</returns>
		public static ISerializationReflectionMap GetTypeMap(Type target)
		{
			target.ThrowIfNull(nameof(target));
			return TypeMapCache.GetOrAdd(target, (type) => new SerializationReflectionMap(type));
		}

		/// <summary>
		/// Clears the cached type information used by the serializers, including the search for types with type resolution attributes.
		/// Call this after loading additional assemblies at runtime, so that the types they define are taken into account.
		/// </summary>
		public static void ClearCaches()
		{
			TypeMapCache.Clear();
			LookupTypeInfoCache.Clear();
			SequenceTypeInfoCache.Clear();
			TypeReflectionUtilities.ClearCache();
			CachesCleared?.Invoke();
		}
	}
}