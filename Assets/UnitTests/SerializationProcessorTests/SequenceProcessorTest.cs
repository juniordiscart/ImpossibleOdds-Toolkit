using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests the sequence processor directly. The context uses the JSON definition, so that the elements are processed further.
	/// </summary>
	public class SequenceProcessorTest
	{
		public enum Fruit
		{
			Apple,
			Pear
		}

		private static SerializationContext JsonContext => new SerializationContext(new JsonSerializationDefinition());

		private static SequenceProcessor CreateProcessor(bool parallel = false)
		{
			return new SequenceProcessor(new JsonSequenceConfiguration())
			{
				ParallelProcessingFeature = new ParallelProcessingFeature { Enabled = parallel }
			};
		}

		[Test]
		public void ConstructorRejectsNullConfiguration()
		{
			Assert.Throws<ArgumentNullException>(() => new SequenceProcessor(null));
		}

		[Test]
		public void ChecksRequireADefinitionAndATargetType()
		{
			SequenceProcessor processor = CreateProcessor();

			Assert.Throws<ArgumentNullException>(() => processor.CanSerialize(new List<int>(), null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(typeof(List<int>), new List<object>(), null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize((Type)null, new List<object>(), new JsonSerializationDefinition()));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(new List<int>(), new List<object>(), null));
		}

		[Test]
		public void AcceptsListsAndNull()
		{
			SequenceProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsTrue(processor.CanSerialize(null, definition));
			Assert.IsTrue(processor.CanSerialize(new List<int>(), definition));
			Assert.IsTrue(processor.CanSerialize(new int[0], definition));
			Assert.IsTrue(processor.CanSerialize(new ArrayList(), definition));

			Assert.IsFalse(processor.CanSerialize("text", definition));
			Assert.IsFalse(processor.CanSerialize(new Dictionary<string, int>(), definition));
			Assert.IsFalse(processor.CanSerialize(new HashSet<int>(), definition), "A collection that isn't an IList isn't a sequence.");
		}

		[Test]
		public void AcceptsListTargetsWithListDataOrNull()
		{
			SequenceProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsTrue(processor.CanDeserialize(typeof(List<int>), new List<object>(), definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(int[]), new List<object>(), definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(List<int>), null, definition));

			Assert.IsFalse(processor.CanDeserialize(typeof(List<int>), "text", definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(List<int>), new Dictionary<string, object>(), definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(HashSet<int>), new List<object>(), definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(string), new List<object>(), definition));

			Assert.IsTrue(processor.CanDeserialize(new List<int>(), new List<object>(), definition));
			Assert.IsFalse(processor.CanDeserialize((object)null, new List<object>(), definition), "There's nothing to apply the data onto.");
		}

		[Test]
		public void NullIsSerializedAndDeserializedAsNull()
		{
			SequenceProcessor processor = CreateProcessor();

			Assert.IsTrue(processor.TrySerialize(null, JsonContext, out object serialized));
			Assert.IsNull(serialized);
			Assert.IsTrue(processor.TryDeserialize(typeof(List<int>), null, JsonContext, out object deserialized));
			Assert.IsNull(deserialized);
		}

		[Test]
		public void SerializesIntoTheConfiguredSequenceType()
		{
			object serialized = CreateProcessor().SerializeValue(new JsonSerializationDefinition(), new[] { 1, 2, 3 });

			Assert.IsInstanceOf<List<object>>(serialized, "The JSON configuration creates a List<object>, whatever the source type.");
			CollectionAssert.AreEqual(new object[] { 1, 2, 3 }, (IList)serialized);
		}

		[Test]
		public void SerializesIntoAFixedSizeSequence()
		{
			// E.g. the Photon WebRPC body definition, which creates arrays because Photon can't send lists.
			SequenceProcessor processor = new SequenceProcessor(new SequenceSerializationConfiguration<JsonArrayAttribute, JsonIndexAttribute>(capacity => new object[capacity]));

			object serialized = processor.SerializeValue(new JsonSerializationDefinition(), new List<int> { 1, 2, 3 });

			Assert.IsInstanceOf<object[]>(serialized);
			CollectionAssert.AreEqual(new object[] { 1, 2, 3 }, (IList)serialized);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, (List<int>)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(List<int>), serialized));
		}

		[Test]
		public void ElementsAreSerializedFurther()
		{
			object serialized = CreateProcessor().SerializeValue(new JsonSerializationDefinition(), new List<Fruit> { Fruit.Pear, Fruit.Apple });

			CollectionAssert.AreEqual(new object[] { 1, 0 }, (IList)serialized, "The enums are serialized to their number.");
		}

		[Test]
		public void NestedListsRoundTrip()
		{
			List<List<int>> value = new List<List<int>> { new List<int> { 1, 2 }, new List<int>(), null, new List<int> { 3 } };
			SequenceProcessor processor = CreateProcessor();

			object serialized = processor.SerializeValue(new JsonSerializationDefinition(), value);
			List<List<int>> result = (List<List<int>>)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(List<List<int>>), serialized);

			Assert.AreEqual(value.Count, result.Count);
			CollectionAssert.AreEqual(value[0], result[0]);
			CollectionAssert.IsEmpty(result[1]);
			Assert.IsNull(result[2]);
			CollectionAssert.AreEqual(value[3], result[3]);
		}

		[Test]
		public void DeserializesIntoListsAndArrays()
		{
			SequenceProcessor processor = CreateProcessor();
			List<object> data = new List<object> { 1L, 2L, 3L };

			List<int> list = (List<int>)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(List<int>), data);
			int[] array = (int[])processor.DeserializeValue(new JsonSerializationDefinition(), typeof(int[]), data);
			ArrayList untyped = (ArrayList)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(ArrayList), data);

			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, list, "The longs of the data are converted to the element type.");
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, array);
			CollectionAssert.AreEqual(data, untyped, "Without an element type, the values are kept as they are.");
		}

		[Test]
		public void NullElementIntoValueTypeThrows()
		{
			SequenceProcessor processor = CreateProcessor();

			Assert.Throws<SerializationException>(() => processor.DeserializeValue(new JsonSerializationDefinition(), typeof(List<int>), new List<object> { 1L, null }));
		}

		[Test]
		public void NullElementIntoNullableTypeIsKept()
		{
			List<int?> result = (List<int?>)CreateProcessor().DeserializeValue(new JsonSerializationDefinition(), typeof(List<int?>), new List<object> { 1L, null });

			CollectionAssert.AreEqual(new int?[] { 1, null }, result);
		}

		[Test]
		public void DeserializingIntoAnExistingListReplacesItsContents([Values(false, true)] bool parallel)
		{
			List<int> target = new List<int> { 1, 2, 3 };
			List<object> data = new List<object> { 9L };
			if (parallel)
			{
				data = Enumerable.Range(0, ParallelProcessingExtensions.MinimumParallelItemCount).Select(i => (object)(long)i).ToList();
			}

			Assert.IsTrue(CreateProcessor(parallel).TryDeserialize(target, data, JsonContext));

			CollectionAssert.AreEqual(data.Select(value => (int)(long)value), target);
		}

		[Test]
		public void DeserializingAnEmptySequenceIntoAnExistingListEmptiesIt()
		{
			List<int> target = new List<int> { 1, 2, 3 };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new List<object>(), JsonContext));

			CollectionAssert.IsEmpty(target);
		}

		[Test]
		public void DeserializingIntoALongerArrayResetsTheRemainingEntries()
		{
			int[] target = { 1, 2, 3 };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new List<object> { 9L }, JsonContext));

			CollectionAssert.AreEqual(new[] { 9, 0, 0 }, target);
		}

		[Test]
		public void DeserializingIntoAReadOnlyListThrowsAndLeavesItUntouched()
		{
			List<int> values = new List<int> { 1, 2 };
			ReadOnlyCollection<int> target = values.AsReadOnly();

			Assert.Throws<SerializationException>(() => CreateProcessor().TryDeserialize(target, new List<object> { 9L }, JsonContext));
			CollectionAssert.AreEqual(new[] { 1, 2 }, values);
		}

		[Test]
		public void DeserializingIntoAnExistingListGrowsIt()
		{
			List<int> target = new List<int> { 1 };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new List<object> { 7L, 8L, 9L }, JsonContext));

			CollectionAssert.AreEqual(new[] { 7, 8, 9 }, target);
		}

		[Test]
		public void DeserializingNullIntoAnExistingListLeavesItUntouched()
		{
			List<int> target = new List<int> { 1, 2 };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, null, JsonContext));

			CollectionAssert.AreEqual(new[] { 1, 2 }, target);
		}

		[Test]
		public void DeserializingIntoAnArrayThatIsTooShortThrows()
		{
			int[] target = { 5 };

			Assert.Throws<SerializationException>(() => CreateProcessor().TryDeserialize(target, new List<object> { 1L, 2L }, JsonContext));
			Assert.AreEqual(5, target[0], "The array is left intact when the data doesn't fit.");
		}

		[Test]
		public void ParallelProcessingKeepsTheOrder()
		{
			List<int> value = Enumerable.Range(0, ParallelProcessingExtensions.MinimumParallelItemCount * 4).ToList();

			object sequential = CreateProcessor(false).SerializeValue(new JsonSerializationDefinition(), value);
			object parallel = CreateProcessor(true).SerializeValue(new JsonSerializationDefinition(), value);
			CollectionAssert.AreEqual((IList)sequential, (IList)parallel);

			List<int> result = (List<int>)CreateProcessor(true).DeserializeValue(new JsonSerializationDefinition(), typeof(List<int>), parallel);
			CollectionAssert.AreEqual(value, result);
		}

		public class NoParameterlessConstructorList : List<int>
		{
			public NoParameterlessConstructorList(int capacity)
			: base(capacity)
			{ }
		}

		[TestCase(typeof(IList<int>))]
		[TestCase(typeof(ICollection<int>))]
		[TestCase(typeof(IEnumerable<int>))]
		[TestCase(typeof(IReadOnlyList<int>))]
		[TestCase(typeof(IReadOnlyCollection<int>))]
		public void ListInterfacesAreDeserializedAsList(Type targetType)
		{
			SequenceProcessor processor = CreateProcessor();
			Assert.IsTrue(processor.CanDeserialize(targetType, new List<object>(), new JsonSerializationDefinition()));

			object result = processor.DeserializeValue(new JsonSerializationDefinition(), targetType, new List<object> { 1L, 2L });

			Assert.IsInstanceOf<List<int>>(result);
			CollectionAssert.AreEqual(new[] { 1, 2 }, (IList)result);
		}

		[Test]
		public void UntypedListInterfaceIsDeserializedAsListOfObjects()
		{
			object result = CreateProcessor().DeserializeValue(new JsonSerializationDefinition(), typeof(IList), new List<object> { 1L, "a" });

			Assert.IsInstanceOf<List<object>>(result);
			CollectionAssert.AreEqual(new object[] { 1L, "a" }, (IList)result);
		}

		[TestCase(typeof(ReadOnlyCollection<int>))]
		[TestCase(typeof(NoParameterlessConstructorList))]
		[TestCase(typeof(int[,]))]
		public void TargetsThatCantBeCreatedAreDeclined(Type targetType)
		{
			SequenceProcessor processor = CreateProcessor();

			Assert.IsFalse(processor.CanDeserialize(targetType, new List<object>(), new JsonSerializationDefinition()));
			Assert.IsFalse(processor.TryDeserialize(targetType, new List<object> { 1L }, JsonContext, out _), "Declined rather than failing to create it, so that another processor may handle it.");
		}

		[Test]
		public void ExistingTargetThatCantBeCreatedIsStillFilled()
		{
			NoParameterlessConstructorList target = new NoParameterlessConstructorList(2);

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new List<object> { 1L, 2L }, JsonContext));

			CollectionAssert.AreEqual(new[] { 1, 2 }, target);
		}
	}
}
