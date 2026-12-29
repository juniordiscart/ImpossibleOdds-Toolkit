using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The exact match processor passes values through that need no processing:
	/// when serializing, values of a type the definition supports, and when deserializing, data that already is of the target type.
	/// </summary>
	public class ExactMatchProcessorTest
	{
		private static TestSerializationDefinition CreateDefinition(params Type[] supportedTypes)
		{
			return new TestSerializationDefinition(new HashSet<Type>(supportedTypes));
		}

		[Test]
		public void ValuesOfASupportedTypeAreSerializedAsIs()
		{
			ExactMatchProcessor processor = new ExactMatchProcessor();
			TestSerializationDefinition definition = CreateDefinition(typeof(int), typeof(string), typeof(Guid));
			object number = 123;
			Guid id = Guid.NewGuid();

			Assert.AreSame(number, processor.SerializeValue(definition, number));
			Assert.AreSame("text", processor.SerializeValue(definition, "text"));
			Assert.AreEqual(id, processor.SerializeValue(definition, id));
		}

		[Test]
		public void ValuesOfAnUnsupportedTypeAreNotSerialized()
		{
			ExactMatchProcessor processor = new ExactMatchProcessor();
			SerializationContext context = new SerializationContext(CreateDefinition(typeof(int)));

			Assert.IsFalse(processor.TrySerialize(123L, context, out _), "The type must match exactly, without conversion.");
			Assert.IsFalse(processor.TrySerialize(123f, context, out _));
			Assert.IsFalse(processor.TrySerialize("123", context, out _));
			Assert.IsFalse(processor.TrySerialize(null, context, out _));
		}

		[Test]
		public void DataOfTheTargetTypeIsDeserializedAsIs()
		{
			ExactMatchProcessor processor = new ExactMatchProcessor();
			TestSerializationDefinition definition = CreateDefinition();
			object number = 123;
			List<object> list = new List<object>();

			Assert.AreSame(number, processor.DeserializeValue(definition, typeof(int), number));
			Assert.AreSame(list, processor.DeserializeValue(definition, typeof(IList), list), "Data that is an instance of the target type matches as well.");
			Assert.AreSame(number, processor.DeserializeValue(definition, typeof(object), number));
			Assert.IsNull(processor.DeserializeValue(definition, typeof(string), null), "Null matches a type that can hold it.");
		}

		[Test]
		public void DataOfAnotherTypeIsNotDeserialized()
		{
			ExactMatchProcessor processor = new ExactMatchProcessor();
			SerializationContext context = new SerializationContext(CreateDefinition(typeof(int), typeof(long), typeof(float)));

			Assert.IsFalse(processor.TryDeserialize(typeof(int), 123L, context, out _), "Conversions are left to other processors.");
			Assert.IsFalse(processor.TryDeserialize(typeof(float), 123, context, out _));
			Assert.IsFalse(processor.TryDeserialize(typeof(int), "123", context, out _));
			Assert.IsFalse(processor.TryDeserialize(typeof(int), null, context, out _), "Null for a type that can't hold it is left to the null value processor.");
		}
	}
}
