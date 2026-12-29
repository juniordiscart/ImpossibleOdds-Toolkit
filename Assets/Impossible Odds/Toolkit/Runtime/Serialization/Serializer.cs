using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Serialization
{
	public static class Serializer
	{
		/// <summary>
		/// Attempt to serialize the object based on the serialization processors found in the definition of the context.
		/// </summary>
		/// <param name="objectToSerialize">Object to serialize.</param>
		/// <param name="context">Context of the serialization. Create one with the definition to start a new serialization; a processor passes on the context it received.</param>
		/// <returns>A serialized representation of the object.</returns>
		public static object Serialize(object objectToSerialize, in SerializationContext context)
		{
			ThrowIfInvalid(context, nameof(context));

			SerializationContext nested = context.Enter();
			try
			{
				return SerializeCore(objectToSerialize, nested);
			}
			catch (Exception e) when (IsUnexpected(e))
			{
				throw new SerializationException($"Failed to process value of type {objectToSerialize?.GetType().Name ?? "null"}: {e.GetType().Name}: {e.Message}", e);
			}
		}

		private static object SerializeCore(object objectToSerialize, in SerializationContext context)
		{
			ISerializationDefinition serializationDefinition = context.Definition;

			if (serializationDefinition.SerializationProcessors == null)
			{
				throw new SerializationException($"No serialization processors defined in the definition of type {serializationDefinition.GetType().Name}.");
			}

			if (SerializeObject(serializationDefinition.SerializationProcessors, objectToSerialize, context, out object result))
			{
				return result;
			}

			if (objectToSerialize == null)
			{
				throw new SerializationException("Failed to process null value.");
			}

			throw new SerializationException($"Failed to process value of type {objectToSerialize.GetType().Name}.");
		}

		/// <summary>
		/// Attempt to serialize the object based on the serialization processors found in the definition of the context and return it as the requested type TTarget.
		/// </summary>
		/// <param name="objectToSerialize">Object to serialize.</param>
		/// <param name="context">Context of the serialization. Create one with the definition to start a new serialization; a processor passes on the context it received.</param>
		/// <typeparam name="TTarget">The expected return type of the serialized object.</typeparam>
		/// <returns>A serialized representation of the object.</returns>
		public static TTarget Serialize<TTarget>(object objectToSerialize, in SerializationContext context)
		{
			object serializedObject = Serialize(objectToSerialize, context);

			if (serializedObject is TTarget target)
			{
				return target;
			}

			throw new SerializationException($"The serialized result is not of type {typeof(TTarget).Name}.");
		}

		/// <summary>
		/// Deserialize the data into a new instance of the target type based on the deserialization processors found in the definition of the context.
		/// </summary>
		/// <param name="dataToDeserialize">Data to apply to the instance.</param>
		/// <param name="context">Context of the deserialization. Create one with the definition to start a new deserialization; a processor passes on the context it received.</param>
		/// <typeparam name="TTarget">Type of deserialized instance.</typeparam>
		/// <returns>An instance of the target type with the data applied onto it.</returns>
		public static TTarget Deserialize<TTarget>(object dataToDeserialize, in SerializationContext context)
		{
			return (TTarget)Deserialize(typeof(TTarget), dataToDeserialize, context);
		}

		/// <summary>
		/// Deserialize the data into a new instance of the target type based on the deserialization processors found in the definition of the context.
		/// </summary>
		/// <param name="targetType">Type of deserialized instance.</param>
		/// <param name="dataToDeserialize">Data to apply to the instance.</param>
		/// <param name="context">Context of the deserialization. Create one with the definition to start a new deserialization; a processor passes on the context it received.</param>
		/// <returns>An instance of the target type with the data applied onto it.</returns>
		public static object Deserialize(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			ThrowIfInvalid(context, nameof(context));
			targetType.ThrowIfNull(nameof(targetType));

			SerializationContext nested = context.Enter();
			try
			{
				return DeserializeCore(targetType, dataToDeserialize, nested);
			}
			catch (Exception e) when (IsUnexpected(e))
			{
				throw new SerializationException($"Failed to deserialize a source value to target type {targetType.Name}: {e.GetType().Name}: {e.Message}", e);
			}
		}

		private static object DeserializeCore(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			ISerializationDefinition deserializationDefinition = context.Definition;

			// A nullable value type that has a value is deserialized as its underlying type. The boxed result can be assigned to the nullable type directly.
			// Without a value, the nullable type itself is kept, so that it resolves to null.
			if ((dataToDeserialize != null) && (Nullable.GetUnderlyingType(targetType) is Type underlyingType))
			{
				targetType = underlyingType;
			}

			if (deserializationDefinition.DeserializationProcessors == null)
			{
				throw new SerializationException($"No deserialization processors are defined in the definition of type {deserializationDefinition.GetType().Name}.");
			}

			if (DeserializeObject(deserializationDefinition.DeserializationProcessors, targetType, dataToDeserialize, context, out object result))
			{
				return result;
			}

			throw new SerializationException($"Failed to deserialize a source value to target type {targetType.Name}.{GetUnsupportedTargetHint(targetType)}");
		}

		/// <summary>
		/// Deserialize the data onto an exiting object based on the deserialization processors found in the definition of the context.
		/// </summary>
		/// <param name="deserializationTarget">Object onto which the data is applied.</param>
		/// <param name="dataToDeserialize">Data to apply to the target.</param>
		/// <param name="context">Context of the deserialization. Create one with the definition to start a new deserialization; a processor passes on the context it received.</param>
		public static void Deserialize(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			ThrowIfInvalid(context, nameof(context));
			deserializationTarget.ThrowIfNull(nameof(deserializationTarget));

			SerializationContext nested = context.Enter();
			try
			{
				DeserializeCore(deserializationTarget, dataToDeserialize, nested);
			}
			catch (Exception e) when (IsUnexpected(e))
			{
				throw new SerializationException($"Failed to deserialize a source value to a target instance of type {deserializationTarget.GetType().Name}: {e.GetType().Name}: {e.Message}", e);
			}
		}

		private static void DeserializeCore(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			ISerializationDefinition deserializationDefinition = context.Definition;

			if (deserializationDefinition.DeserializationProcessors == null)
			{
				throw new SerializationException($"No deserialization processors are defined in the definition of type {deserializationDefinition.GetType().Name}.");
			}

			if (DeserializeObjectDirectly(deserializationDefinition.DeserializationProcessors, deserializationTarget, dataToDeserialize, context))
			{
				return;
			}

			throw new SerializationException($"Failed to deserialize a source value to a target instance of type {deserializationTarget.GetType().Name}.");
		}

		/// <summary>
		/// A hint at why no processor accepted the target type, for the types that commonly cause it.
		/// </summary>
		private static string GetUnsupportedTargetHint(Type targetType)
		{
			if (targetType.IsInterface || targetType.IsAbstract)
			{
				return $" No processor knows which type to create for the {(targetType.IsInterface ? "interface" : "abstract type")}.";
			}

			bool isCollection = typeof(IList).IsAssignableFrom(targetType) || typeof(IDictionary).IsAssignableFrom(targetType);
			if (isCollection && !targetType.IsArray && !targetType.IsValueType && (targetType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) == null))
			{
				return " The collection type has no parameterless constructor to create it with.";
			}

			return string.Empty;
		}

		/// <summary>
		/// An exception that a processor lets out, other than one of this toolkit, e.g. a JsonException for text that JSON can't represent, or a cancellation.
		/// Such an exception is wrapped in a SerializationException, so that only exceptions of this toolkit come out of the serializer.
		/// </summary>
		private static bool IsUnexpected(Exception e)
		{
			return (e is not ImpossibleOddsException) && (e is not OperationCanceledException);
		}

		private static void ThrowIfInvalid(in SerializationContext context, string argumentName)
		{
			if (!context.IsValid)
			{
				throw new ArgumentException($"The context has no serialization definition. Create it with the constructor of {nameof(SerializationContext)}.", argumentName);
			}
		}

		// The processors are walked by index: a foreach over the interface would allocate an enumerator for every value.
		private static bool SerializeObject(IReadOnlyList<ISerializationProcessor> processors, object objectToSerialize, in SerializationContext context, out object result)
		{
			for (int i = 0; i < processors.Count; ++i)
			{
				if (processors[i].TrySerialize(objectToSerialize, context, out result))
				{
					return true;
				}
			}

			result = null;
			return false;
		}

		private static bool DeserializeObject(IReadOnlyList<IDeserializationProcessor> processors, Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			for (int i = 0; i < processors.Count; ++i)
			{
				if (processors[i].TryDeserialize(targetType, dataToDeserialize, context, out result))
				{
					return true;
				}
			}

			result = null;
			return false;
		}

		private static bool DeserializeObjectDirectly(IReadOnlyList<IDeserializationProcessor> processors, object deserializationTarget, object dataToDeserialize, in SerializationContext context)
		{
			for (int i = 0; i < processors.Count; ++i)
			{
				if ((processors[i] is IDeserializationToTargetProcessor toTargetProcessor) &&
				    toTargetProcessor.TryDeserialize(deserializationTarget, dataToDeserialize, context))
				{
					return true;
				}
			}

			return false;
		}
	}
}