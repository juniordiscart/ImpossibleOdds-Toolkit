using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Calls a processor directly, with a context for the given definition.
	/// </summary>
	public static class ProcessorTestExtensions
	{
		/// <summary>
		/// Serializes the value, and fails the test if the processor doesn't accept it.
		/// </summary>
		public static object SerializeValue(this ISerializationProcessor processor, ISerializationDefinition definition, object value)
		{
			Assert.IsTrue(processor.TrySerialize(value, new SerializationContext(definition), out object result), $"{processor.GetType().Name} doesn't accept the value {value}.");
			return result;
		}

		/// <summary>
		/// Deserializes the data, and fails the test if the processor doesn't accept it.
		/// </summary>
		public static object DeserializeValue(this IDeserializationProcessor processor, ISerializationDefinition definition, Type targetType, object data)
		{
			Assert.IsTrue(processor.TryDeserialize(targetType, data, new SerializationContext(definition), out object result), $"{processor.GetType().Name} doesn't accept the data {data} for type {targetType?.Name}.");
			return result;
		}
	}
}
