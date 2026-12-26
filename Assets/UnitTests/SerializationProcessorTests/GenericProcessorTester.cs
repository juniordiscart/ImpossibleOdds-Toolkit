using System;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	public class CanSerializeTestData
	{
		public List<Type> supportedTypes;
		public List<object> passingValues;
		public List<object> failingValues;
	}

	public class CanDeserializeTestData
	{
		public List<DeserializationThrowingValue> throwingValues;
		public List<CanDeserializeValue> passingValues;
		public List<CanDeserializeValue> failingValues;
	}

	public class SerializeTestData
	{
		public List<Type> supportedTypes;
		public List<SerializationThrowingValue> throwingValues;
		public List<SerializeValue> passingValues;
	}

	public class DeserializeTestData
	{
		public List<DeserializationThrowingValue> throwingValues;
		public List<DeserializeValue> passingValues;
	}

	public class CanDeserializeValue : Tuple<Type, object>
	{
		public CanDeserializeValue(Type targetType, object value) : base(targetType, value)
		{ }

		public Type TargetType => Item1;
		public object Value => Item2;
	}

	public class SerializeValue : Tuple<Type, object>
	{
		public SerializeValue(Type resultType, object value) : base(resultType, value)
		{ }

		public Type ResultType => Item1;
		public object Value => Item2;
	}

	public class SerializationThrowingValue : Tuple<Type, object>
	{
		public SerializationThrowingValue(Type exceptionType, object value) : base(exceptionType, value)
		{ }

		public Type ExceptionType => Item1;
		public object Value => Item2;
	}

	public class DeserializationThrowingValue : Tuple<Type, Type, object>
	{
		public DeserializationThrowingValue(Type exceptionType, Type targetType, object value) : base(exceptionType, targetType, value)
		{ }

		public Type ExceptionType => Item1;
		public Type TargetType => Item2;
		public object Value => Item3;
	}

	public class DeserializeValue : Tuple<Type, object>
	{
		public DeserializeValue(Type targetType, object value) : base(targetType, value)
		{ }

		public Type TargetType => Item1;
		public object Value => Item2;
	}

	public static class GenericSerializationProcessorTester<TProcessor>
	where TProcessor : ISerializationProcessor
	{
		/// <summary>
		/// Tests the check of the processor, e.g. processor.CanSerialize, which isn't part of the processor interface.
		/// </summary>
		public static void CanSerializeTest(Func<object, ISerializationDefinition, bool> canSerialize, ISerializationDefinition definition, HashSet<Type> supportedTypes, IEnumerable<CanSerializeTestData> testDataList)
		{
			if (testDataList == null)
			{
				return;
			}

			foreach(CanSerializeTestData testData in testDataList)
			{
				supportedTypes.Clear();
				if (testData.supportedTypes != null)
				{
					foreach(Type supportedDataType in testData.supportedTypes)
					{
						supportedTypes.Add(supportedDataType);
					}
				}

				if (testData.passingValues != null)
				{
					foreach (object passingTestValue in testData.passingValues)
					{
						Assert.IsTrue(canSerialize(passingTestValue, definition));
						Assert.Throws<ArgumentNullException>(() => canSerialize(passingTestValue, null), "The check is expected to require a definition.");
					}
				}

				if (testData.failingValues != null)
				{
					foreach(object failingTestValue in testData.failingValues)
					{
						Assert.IsFalse(canSerialize(failingTestValue, definition));
					}
				}
			}
		}

		public static void SerializeTest(TProcessor processor, ISerializationDefinition definition, HashSet<Type> supportedTypes, IEnumerable<SerializeTestData> testDataList)
		{
			if (testDataList == null)
			{
				return;
			}

			foreach(SerializeTestData testData in testDataList)
			{
				supportedTypes.Clear();
				if (testData.supportedTypes != null)
				{
					foreach (Type supportedDataType in testData.supportedTypes)
					{
						supportedTypes.Add(supportedDataType);
					}
				}

				if (testData.throwingValues != null)
				{
					foreach(SerializationThrowingValue throwingValue in testData.throwingValues)
					{
						AssertNotSerialized(processor, definition, throwingValue);
					}
				}

				if (testData.passingValues != null)
				{
					foreach(SerializeValue passingValue in testData.passingValues)
					{
						Assert.IsTrue(processor.TrySerialize(passingValue.Value, new SerializationContext(definition), out object result), $"The processor doesn't accept the value {passingValue.Value}.");
						Assert.IsInstanceOf(passingValue.ResultType, result);
					}
				}
			}
		}

		/// <summary>
		/// The value must not be serialized: the processor throws the expected exception or, when a SerializationException is expected, it may also not accept the value.
		/// </summary>
		private static void AssertNotSerialized(TProcessor processor, ISerializationDefinition definition, SerializationThrowingValue throwingValue)
		{
			bool accepted;
			try
			{
				accepted = processor.TrySerialize(throwingValue.Value, new SerializationContext(definition), out _);
			}
			catch (Exception e)
			{
				Assert.AreEqual(throwingValue.ExceptionType, e.GetType(), $"The value {throwingValue.Value} threw an unexpected exception: {e}");
				return;
			}

			// Not accepting it is how a processor now tells that it can't handle it, which used to throw a SerializationException.
			Assert.IsFalse(accepted, $"The value {throwingValue.Value} was expected to throw a {throwingValue.ExceptionType.Name}, but the processor handled it.");
			Assert.AreEqual(typeof(SerializationException), throwingValue.ExceptionType, $"The value {throwingValue.Value} was expected to throw a {throwingValue.ExceptionType.Name}, but the processor only didn't accept it.");
		}
	}

	public static class GenericDeserializationProcessorTester<TProcessor>
	where TProcessor : IDeserializationProcessor
	{
		/// <summary>
		/// Tests the check of the processor, e.g. processor.CanDeserialize, which isn't part of the processor interface.
		/// </summary>
		public static void CanDeserializeTest(Func<Type, object, ISerializationDefinition, bool> canDeserialize, ISerializationDefinition definition, IEnumerable<CanDeserializeTestData> testDataList)
		{
			if (testDataList == null)
			{
				return;
			}

			foreach(CanDeserializeTestData testData in testDataList)
			{
				if (testData.throwingValues != null)
				{
					foreach(DeserializationThrowingValue throwingValue in testData.throwingValues)
					{
						Assert.Throws(throwingValue.ExceptionType, () => canDeserialize(throwingValue.TargetType, throwingValue.Value, definition));
					}
				}

				if (testData.passingValues != null)
				{
					foreach(CanDeserializeValue passingValue in testData.passingValues)
					{
						Assert.IsTrue(canDeserialize(passingValue.TargetType, passingValue.Value, definition));
						Assert.Throws<ArgumentNullException>(() => canDeserialize(passingValue.TargetType, passingValue.Value, null), "The check is expected to require a definition.");
					}
				}

				if (testData.failingValues != null)
				{
					foreach(CanDeserializeValue failingValue in testData.failingValues)
					{
						Assert.IsFalse(canDeserialize(failingValue.TargetType, failingValue.Value, definition));
					}
				}
			}
		}

		public static void DeserializeTests(TProcessor processor, ISerializationDefinition definition, IEnumerable<DeserializeTestData> testDataList)
		{
			if (testDataList == null)
			{
				return;
			}

			foreach(DeserializeTestData testData in testDataList)
			{
				if (testData.throwingValues != null)
				{
					foreach(DeserializationThrowingValue throwingValue in testData.throwingValues)
					{
						AssertNotDeserialized(processor, definition, throwingValue);
					}
				}

				if (testData.passingValues != null)
				{
					foreach(DeserializeValue passingValue in testData.passingValues)
					{
						// There's no direct assertion to test whether a target type can be assigned null.
						// So a check is performed first to see if the result is null. If so, assert that the type
						// can accept null values. Otherwise, assert that the result is of the expected type.
						Assert.IsTrue(processor.TryDeserialize(passingValue.TargetType, passingValue.Value, new SerializationContext(definition), out object result), $"The processor doesn't accept the data {passingValue.Value} for type {passingValue.TargetType.Name}.");
						if (result == null)
						{
							Assert.IsTrue(SerializationUtilities.IsNullableType(passingValue.TargetType));
						}
						else
						{
							Assert.IsInstanceOf(passingValue.TargetType, result);
						}
					}
				}
			}
		}

		/// <summary>
		/// The data must not be deserialized: the processor throws the expected exception or, when a SerializationException is expected, it may also not accept the data.
		/// </summary>
		private static void AssertNotDeserialized(TProcessor processor, ISerializationDefinition definition, DeserializationThrowingValue throwingValue)
		{
			bool accepted;
			try
			{
				accepted = processor.TryDeserialize(throwingValue.TargetType, throwingValue.Value, new SerializationContext(definition), out _);
			}
			catch (Exception e)
			{
				Assert.AreEqual(throwingValue.ExceptionType, e.GetType(), $"The data {throwingValue.Value} threw an unexpected exception: {e}");
				return;
			}

			// Not accepting it is how a processor now tells that it can't handle it, which used to throw a SerializationException.
			Assert.IsFalse(accepted, $"The data {throwingValue.Value} was expected to throw a {throwingValue.ExceptionType.Name}, but the processor handled it.");
			Assert.AreEqual(typeof(SerializationException), throwingValue.ExceptionType, $"The data {throwingValue.Value} was expected to throw a {throwingValue.ExceptionType.Name}, but the processor only didn't accept it.");
		}
	}
}