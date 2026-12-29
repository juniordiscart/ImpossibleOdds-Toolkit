using System;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	/// <summary>
	/// The null value processor only deserializes null: into null for a type that can hold it, and throws for one that can't.
	/// </summary>
	public class NullValueProcessorTest
	{
		private static TestSerializationDefinition Definition => new TestSerializationDefinition(new HashSet<Type>());

		[TestCase(typeof(string))]
		[TestCase(typeof(object))]
		[TestCase(typeof(int?))]
		[TestCase(typeof(List<int>))]
		public void NullIsDeserializedIntoATypeThatCanHoldIt(Type targetType)
		{
			Assert.IsNull(new NullValueProcessor().DeserializeValue(Definition, targetType, null));
		}

		[TestCase(typeof(int))]
		[TestCase(typeof(float))]
		[TestCase(typeof(DateTime))]
		[TestCase(typeof(Vector3))]
		public void NullIntoATypeThatCantHoldItThrows(Type targetType)
		{
			// Not silently replaced by the default value of the type.
			SerializationException exception = Assert.Throws<SerializationException>(() => new NullValueProcessor().TryDeserialize(targetType, null, new SerializationContext(Definition), out _));
			StringAssert.Contains(targetType.Name, exception.Message);
		}

		[Test]
		public void DataOtherThanNullIsNotAccepted()
		{
			SerializationContext context = new SerializationContext(Definition);

			Assert.IsFalse(new NullValueProcessor().TryDeserialize(typeof(string), string.Empty, context, out _));
			Assert.IsFalse(new NullValueProcessor().TryDeserialize(typeof(int), 0, context, out _));
		}
	}
}
