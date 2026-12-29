using System;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The serializer asks the processors of the definition in order, and the first one that accepts a value processes it.
	/// A nullable value type is deserialized as its underlying type, and a processor that fails is reported with an exception of this toolkit.
	/// </summary>
	public class SerializerTest
	{
		/// <summary>
		/// Accepts every value or none, and tells which processor it was by its result.
		/// </summary>
		private class FixedResultProcessor : ISerializationProcessor, IDeserializationProcessor
		{
			private readonly bool accepts;
			private readonly string result;

			public FixedResultProcessor(bool accepts, string result)
			{
				this.accepts = accepts;
				this.result = result;
			}

			public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object serialized)
			{
				serialized = accepts ? result : null;
				return accepts;
			}

			public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object deserialized)
			{
				deserialized = accepts ? result : null;
				return accepts;
			}
		}

		/// <summary>
		/// Fails on every value, with the exception it's given. A value of 1 is passed on to the serializer as 0 first, so that the failure happens one level deeper.
		/// </summary>
		private class ThrowingProcessor : ISerializationProcessor, IDeserializationToTargetProcessor
		{
			private readonly Func<Exception> createException;

			public ThrowingProcessor(Func<Exception> createException)
			{
				this.createException = createException;
			}

			public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object serialized)
			{
				if (Equals(objectToSerialize, 1))
				{
					serialized = Serializer.Serialize(0, context);
					return true;
				}

				throw createException();
			}

			public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object deserialized)
			{
				throw createException();
			}

			public bool TryDeserialize(object deserializationTarget, object dataToDeserialize, in SerializationContext context)
			{
				throw createException();
			}
		}

		public enum Fruit
		{
			Apple,
			Pear
		}

		[JsonObject]
		public class NullableOwner
		{
			[JsonField]
			public int? WithValue;

			[JsonField]
			public int? WithoutValue;

			[JsonField]
			public List<float?> Values;
		}

		private static SerializationContext CreateContext(params IProcessor[] processors)
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>());
			definition.SetProcessors(processors);
			return new SerializationContext(definition);
		}

		private static SerializationContext JsonContext => new SerializationContext(new JsonSerializationDefinition());

		[Test]
		public void TheFirstProcessorThatAcceptsTheValueProcessesIt()
		{
			SerializationContext context = CreateContext(new FixedResultProcessor(false, "declined"), new FixedResultProcessor(true, "second"), new FixedResultProcessor(true, "third"));

			Assert.AreEqual("second", Serializer.Serialize(1, context));
			Assert.AreEqual("second", Serializer.Deserialize(typeof(int), 1, context));
		}

		[Test]
		public void ValueThatNoProcessorAcceptsThrows()
		{
			SerializationContext context = CreateContext(new FixedResultProcessor(false, "declined"));

			SerializationException serializeException = Assert.Throws<SerializationException>(() => Serializer.Serialize(new Version(1, 2), context));
			StringAssert.Contains(nameof(Version), serializeException.Message);

			SerializationException deserializeException = Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(Version), "1.2", context));
			StringAssert.Contains(nameof(Version), deserializeException.Message);
		}

		[Test]
		public void AProcessorFailureIsReportedAsASerializationException()
		{
			// Only exceptions of this toolkit come out of the serializer. Any other is kept as the inner exception.
			SerializationContext context = CreateContext(new ThrowingProcessor(() => new InvalidOperationException("processor failure")));

			AssertProcessorFailure(() => Serializer.Serialize(0, context));
			AssertProcessorFailure(() => Serializer.Deserialize(typeof(int), 0, context));
			AssertProcessorFailure(() => Serializer.Deserialize(new List<int>(), 0, context));
		}

		[Test]
		public void AProcessorFailureOneLevelDeeperIsReportedOnce()
		{
			// The serializer of the outer value doesn't wrap the SerializationException of the inner one again.
			SerializationContext context = CreateContext(new ThrowingProcessor(() => new InvalidOperationException("processor failure")));

			AssertProcessorFailure(() => Serializer.Serialize(1, context));
		}

		[Test]
		public void ExceptionsOfThisToolkitAndCancellationPassThrough()
		{
			// E.g. a JsonException for a value that JSON can't represent keeps its type.
			Assert.Throws<JsonException>(() => Serializer.Serialize(0, CreateContext(new ThrowingProcessor(() => new JsonException("format failure")))));
			Assert.Throws<OperationCanceledException>(() => Serializer.Serialize(0, CreateContext(new ThrowingProcessor(() => new OperationCanceledException()))));
		}

		[Test]
		public void NullArgumentsAreRejectedBeforeProcessing()
		{
			SerializationContext context = CreateContext(new ThrowingProcessor(() => new InvalidOperationException("processor failure")));

			Assert.Throws<ArgumentNullException>(() => Serializer.Deserialize((Type)null, 0, context));
			Assert.Throws<ArgumentNullException>(() => Serializer.Deserialize((object)null, 0, context));
		}

		private static void AssertProcessorFailure(TestDelegate action)
		{
			SerializationException exception = Assert.Throws<SerializationException>(action);
			Assert.IsInstanceOf<InvalidOperationException>(exception.InnerException);
			StringAssert.Contains("processor failure", exception.Message);
		}

		private static IEnumerable<TestCaseData> NullableTargets()
		{
			yield return new TestCaseData(typeof(int?), 5L, 5).SetName("NullableTargetIsDeserializedAsItsUnderlyingType(int)");
			yield return new TestCaseData(typeof(Fruit?), "Pear", Fruit.Pear).SetName("NullableTargetIsDeserializedAsItsUnderlyingType(enum)");
			yield return new TestCaseData(typeof(Guid?), "0f8fad5b-d9cb-469f-a165-70867728950e", Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e")).SetName("NullableTargetIsDeserializedAsItsUnderlyingType(Guid)");
			yield return new TestCaseData(typeof(TimeSpan?), "00:01:30", TimeSpan.FromSeconds(90)).SetName("NullableTargetIsDeserializedAsItsUnderlyingType(TimeSpan)");
		}

		[TestCaseSource(nameof(NullableTargets))]
		public void NullableTargetIsDeserializedAsItsUnderlyingType(Type targetType, object data, object expected)
		{
			// The processors only know the underlying type, e.g. the GuidProcessor only accepts a Guid target.
			Assert.AreEqual(expected, Serializer.Deserialize(targetType, data, JsonContext));
		}

		[TestCase(typeof(int?))]
		[TestCase(typeof(Guid?))]
		public void NullIntoANullableTargetIsNull(Type targetType)
		{
			Assert.IsNull(Serializer.Deserialize(targetType, null, JsonContext));
		}

		[Test]
		public void NullableMembersAndEntriesRoundTrip()
		{
			NullableOwner source = new NullableOwner
			{
				WithValue = 5,
				WithoutValue = null,
				Values = new List<float?> { 1.5f, null, -2f }
			};

			NullableOwner result = Serializer.Deserialize<NullableOwner>(Serializer.Serialize(source, JsonContext), JsonContext);

			Assert.AreEqual(5, result.WithValue);
			Assert.IsNull(result.WithoutValue);
			CollectionAssert.AreEqual(new float?[] { 1.5f, null, -2f }, result.Values);
		}
	}
}
