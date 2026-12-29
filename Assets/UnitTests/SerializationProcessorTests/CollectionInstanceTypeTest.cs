using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests which list or dictionary type is created when deserializing to a target type.
	/// </summary>
	public class CollectionInstanceTypeTest
	{
		public abstract class AbstractList : List<int>
		{ }

		public class NoParameterlessConstructorList : List<int>
		{
			public NoParameterlessConstructorList(int capacity)
			: base(capacity)
			{ }
		}

		public class PrivateConstructorList : List<int>
		{
			private PrivateConstructorList()
			{ }
		}

		public abstract class AbstractDictionary : Dictionary<string, int>
		{ }

		public class NoParameterlessConstructorDictionary : Dictionary<string, int>
		{
			public NoParameterlessConstructorDictionary(int capacity)
			: base(capacity)
			{ }
		}

		private static readonly object[] SequenceCases =
		{
			new object[] { typeof(List<int>), typeof(List<int>) },
			new object[] { typeof(int[]), typeof(int[]) },
			new object[] { typeof(ArrayList), typeof(ArrayList) },
			new object[] { typeof(PrivateConstructorList), typeof(PrivateConstructorList) },
			new object[] { typeof(IList<int>), typeof(List<int>) },
			new object[] { typeof(ICollection<int>), typeof(List<int>) },
			new object[] { typeof(IEnumerable<int>), typeof(List<int>) },
			new object[] { typeof(IReadOnlyList<int>), typeof(List<int>) },
			new object[] { typeof(IReadOnlyCollection<int>), typeof(List<int>) },
			new object[] { typeof(IList<List<string>>), typeof(List<List<string>>) },
			new object[] { typeof(IList), typeof(List<object>) }
		};

		private static readonly Type[] UncreatableSequenceTypes =
		{
			typeof(ReadOnlyCollection<int>),
			typeof(AbstractList),
			typeof(NoParameterlessConstructorList),
			typeof(int[,]),
			typeof(List<>),
			typeof(ICollection),
			typeof(IEnumerable),
			typeof(ISet<int>),
			typeof(HashSet<int>),
			typeof(Dictionary<string, int>),
			typeof(string),
			typeof(int)
		};

		private static readonly object[] LookupCases =
		{
			new object[] { typeof(Dictionary<string, int>), typeof(Dictionary<string, int>) },
			new object[] { typeof(SortedDictionary<string, int>), typeof(SortedDictionary<string, int>) },
			new object[] { typeof(Hashtable), typeof(Hashtable) },
			new object[] { typeof(IDictionary<string, int>), typeof(Dictionary<string, int>) },
			new object[] { typeof(IReadOnlyDictionary<int, List<string>>), typeof(Dictionary<int, List<string>>) },
			new object[] { typeof(IDictionary), typeof(Dictionary<object, object>) }
		};

		private static readonly Type[] UncreatableLookupTypes =
		{
			typeof(ReadOnlyDictionary<string, int>),
			typeof(AbstractDictionary),
			typeof(NoParameterlessConstructorDictionary),
			typeof(Dictionary<,>),
			typeof(ICollection<KeyValuePair<string, int>>),
			typeof(List<int>),
			typeof(IList<int>),
			typeof(string)
		};

		[TestCaseSource(nameof(SequenceCases))]
		public void SequenceInstanceTypeIsFound(Type targetType, Type expectedType)
		{
			Assert.IsTrue(SerializationUtilities.TryGetSequenceInstanceType(targetType, out Type instanceType));
			Assert.AreEqual(expectedType, instanceType);
		}

		[TestCaseSource(nameof(UncreatableSequenceTypes))]
		public void SequenceInstanceTypeIsNotFound(Type targetType)
		{
			Assert.IsFalse(SerializationUtilities.TryGetSequenceInstanceType(targetType, out Type instanceType));
			Assert.IsNull(instanceType);
		}

		[TestCaseSource(nameof(LookupCases))]
		public void LookupInstanceTypeIsFound(Type targetType, Type expectedType)
		{
			Assert.IsTrue(SerializationUtilities.TryGetLookupInstanceType(targetType, out Type instanceType));
			Assert.AreEqual(expectedType, instanceType);
		}

		[TestCaseSource(nameof(UncreatableLookupTypes))]
		public void LookupInstanceTypeIsNotFound(Type targetType)
		{
			Assert.IsFalse(SerializationUtilities.TryGetLookupInstanceType(targetType, out Type instanceType));
			Assert.IsNull(instanceType);
		}

		[Test]
		public void NullTargetTypeThrows()
		{
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.TryGetSequenceInstanceType(null, out _));
			Assert.Throws<ArgumentNullException>(() => SerializationUtilities.TryGetLookupInstanceType(null, out _));
		}

		[Test]
		public void ResultsSurviveClearingTheCaches()
		{
			Assert.IsTrue(SerializationUtilities.TryGetSequenceInstanceType(typeof(IList<int>), out _));
			SerializationUtilities.ClearCaches();

			Assert.IsTrue(SerializationUtilities.TryGetSequenceInstanceType(typeof(IList<int>), out Type instanceType));
			Assert.AreEqual(typeof(List<int>), instanceType);
		}

		[Test]
		public void UnsupportedTargetErrorNamesTheCause()
		{
			SerializationContext context = new SerializationContext(new ImpossibleOdds.Json.JsonSerializationDefinition());

			SerializationException interfaceError = Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(ISet<int>), new List<object> { 1L }, context));
			StringAssert.Contains("interface", interfaceError.Message);

			SerializationException constructorError = Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(ReadOnlyCollection<int>), new List<object> { 1L }, context));
			StringAssert.Contains("parameterless constructor", constructorError.Message);
		}
	}
}
