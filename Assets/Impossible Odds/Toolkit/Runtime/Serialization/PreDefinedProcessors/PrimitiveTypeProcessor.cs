using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor for primitive types, e.g. int, bool, float, ...
	/// If a primitive type is not supported by the serialization definition, it is converted to the smallest supported type
	/// that holds every value of it exactly. The target type only depends on the source type, not on the value.
	/// When no such type is supported, it is converted to a string instead, if supported. Otherwise, an exception is thrown,
	/// rather than losing part of the value.
	/// Note: this may not be suitable with binary serializers that will attempt to directly
	/// match the type to the value's binary representation. The type is recommended to
	/// be directly supported by the serialization definition instead.
	/// </summary>
	public class PrimitiveTypeProcessor : ISerializationProcessor, IDeserializationProcessor
	{
		private const string TrueStringAlternative = "1";
		private const string FalseStringAlternative = "0";

		/// <summary>
		/// For each primitive type, the types that hold every one of its values exactly, from the smallest to the largest.
		/// A float holds integers exactly up to 2^24, and a double up to 2^53, so they only hold the integer types up to 16 and 32 bits.
		/// Characters are only converted to integer types, as they can't be converted to floating-point types directly.
		/// </summary>
		private static readonly Dictionary<Type, Type[]> LosslessTargetTypes = new Dictionary<Type, Type[]>()
		{
			{ typeof(bool), new[] { typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double) } },
			{ typeof(byte), new[] { typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double) } },
			{ typeof(sbyte), new[] { typeof(short), typeof(int), typeof(long), typeof(float), typeof(double) } },
			{ typeof(char), new[] { typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong) } },
			{ typeof(short), new[] { typeof(int), typeof(long), typeof(float), typeof(double) } },
			{ typeof(ushort), new[] { typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double) } },
			{ typeof(int), new[] { typeof(long), typeof(double) } },
			{ typeof(uint), new[] { typeof(long), typeof(ulong), typeof(double) } },
			{ typeof(long), Array.Empty<Type>() },
			{ typeof(ulong), Array.Empty<Type>() },
			{ typeof(float), new[] { typeof(double) } },
			{ typeof(double), Array.Empty<Type>() }
		};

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
			ISerializationDefinition definition = context.Definition;

			// Check whether the type is supported at all by the serialization definition...
			if (definition.SupportedTypes.Contains(sourceType))
			{
				return objectToSerialize;
			}

			// Convert the source value to the smallest supported type that holds all of its values.
			if (LosslessTargetTypes.TryGetValue(sourceType, out Type[] targetTypes))
			{
				foreach (Type targetType in targetTypes)
				{
					if (definition.SupportedTypes.Contains(targetType))
					{
						return Convert.ChangeType(objectToSerialize, targetType, definition.FormatProvider);
					}
				}
			}

			// A string holds every value, as long as floating-point values are written with all of their digits.
			if (definition.SupportedTypes.Contains(typeof(string)))
			{
				return ToRoundTripString(objectToSerialize, definition.FormatProvider);
			}

			throw new SerializationException($"Cannot convert the primitive data type {sourceType.Name} to a data type that is supported by the serialization definition of type {definition.GetType().Name} without losing part of its values. None of the supported types holds all of its values, and strings aren't supported either.");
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
			// Converting a number with a fraction to an integer type would round it, and lose the fraction silently.
			if (IsIntegerType(targetType) && HasFraction(dataToDeserialize))
			{
				throw new SerializationException($"The value {dataToDeserialize} has a fraction, so it can't be stored in a value of type {targetType.Name} without losing it.");
			}

			// For booleans, we do an additional test.
			return
				typeof(bool) == targetType ?
					ConvertToBoolean(dataToDeserialize, context.Definition.FormatProvider) :
					Convert.ChangeType(dataToDeserialize, targetType, context.Definition.FormatProvider);
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return (objectToSerialize != null) && objectToSerialize.GetType().IsPrimitive;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			return
				targetType.IsPrimitive &&
				(dataToDeserialize != null) &&
				(LosslessTargetTypes.ContainsKey(dataToDeserialize.GetType()) || dataToDeserialize is string);
		}

		/// <summary>
		/// Converts the value to a string that reads back to the same value. Floating-point values are written
		/// with the fewest digits that do so, falling back to the number of digits that always does.
		/// </summary>
		private static string ToRoundTripString(object value, IFormatProvider formatProvider)
		{
			switch (value)
			{
				case double d:
				{
					string text = d.ToString("R", formatProvider);
					return (double.TryParse(text, NumberStyles.Float, formatProvider, out double check) && check.Equals(d)) ? text : d.ToString("G17", formatProvider);
				}
				case float f:
				{
					string text = f.ToString("R", formatProvider);
					return (float.TryParse(text, NumberStyles.Float, formatProvider, out float check) && check.Equals(f)) ? text : f.ToString("G9", formatProvider);
				}
				default:
					return Convert.ToString(value, formatProvider);
			}
		}

		private static bool IsIntegerType(Type type)
		{
			return
				(type == typeof(sbyte)) || (type == typeof(byte)) || (type == typeof(short)) || (type == typeof(ushort)) ||
				(type == typeof(int)) || (type == typeof(uint)) || (type == typeof(long)) || (type == typeof(ulong));
		}

		private static bool HasFraction(object value)
		{
			return value switch
			{
				double d => Math.Floor(d) != d,
				float f => Math.Floor(f) != f,
				_ => false
			};
		}

		private static object ConvertToBoolean(object objToParse, IFormatProvider formatProvider)
		{
			if (objToParse is string strValue)
			{
				return strValue switch
				{
					TrueStringAlternative => true,
					FalseStringAlternative => false,
					_ => Convert.ChangeType(objToParse, typeof(bool), formatProvider)
				};
			}

			return Convert.ChangeType(objToParse, typeof(bool), formatProvider);
		}
	}
}