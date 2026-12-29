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
	/// Tests the lookup processor directly. The context uses the JSON definition, so that the keys and values are processed further.
	/// </summary>
	public class LookupProcessorTest
	{
		public enum Fruit
		{
			Apple,
			Pear
		}

		private static SerializationContext JsonContext => new SerializationContext(new JsonSerializationDefinition());

		private static LookupProcessor CreateProcessor(bool parallel = false)
		{
			return new LookupProcessor(new JsonLookupConfiguration())
			{
				ParallelProcessingFeature = new ParallelProcessingFeature { Enabled = parallel }
			};
		}

		[Test]
		public void ConstructorRejectsNullConfiguration()
		{
			Assert.Throws<ArgumentNullException>(() => new LookupProcessor(null));
		}

		[Test]
		public void ChecksRequireADefinitionAndATargetType()
		{
			LookupProcessor processor = CreateProcessor();

			Assert.Throws<ArgumentNullException>(() => processor.CanSerialize(new Dictionary<string, int>(), null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(typeof(Dictionary<string, int>), new Dictionary<string, object>(), null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize((Type)null, new Dictionary<string, object>(), new JsonSerializationDefinition()));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(new Dictionary<string, int>(), new Dictionary<string, object>(), null));
		}

		[Test]
		public void AcceptsDictionariesAndNull()
		{
			LookupProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsTrue(processor.CanSerialize(null, definition));
			Assert.IsTrue(processor.CanSerialize(new Dictionary<string, int>(), definition));
			Assert.IsTrue(processor.CanSerialize(new Hashtable(), definition));

			Assert.IsFalse(processor.CanSerialize("text", definition));
			Assert.IsFalse(processor.CanSerialize(new List<int>(), definition));
		}

		[Test]
		public void AcceptsDictionaryTargetsWithDictionaryDataOrNull()
		{
			LookupProcessor processor = CreateProcessor();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsTrue(processor.CanDeserialize(typeof(Dictionary<string, int>), new Dictionary<string, object>(), definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(Hashtable), new Dictionary<string, object>(), definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(Dictionary<string, int>), null, definition));

			Assert.IsFalse(processor.CanDeserialize(typeof(Dictionary<string, int>), new List<object>(), definition));
			Assert.IsFalse(processor.CanDeserialize(typeof(List<int>), new Dictionary<string, object>(), definition));

			Assert.IsTrue(processor.CanDeserialize(new Dictionary<string, int>(), new Dictionary<string, object>(), definition));
			Assert.IsFalse(processor.CanDeserialize((object)null, new Dictionary<string, object>(), definition), "There's nothing to apply the data onto.");
		}

		[Test]
		public void NullIsSerializedAndDeserializedAsNull()
		{
			LookupProcessor processor = CreateProcessor();

			Assert.IsTrue(processor.TrySerialize(null, JsonContext, out object serialized));
			Assert.IsNull(serialized);
			Assert.IsTrue(processor.TryDeserialize(typeof(Dictionary<string, int>), null, JsonContext, out object deserialized));
			Assert.IsNull(deserialized);
		}

		[Test]
		public void SerializesIntoTheConfiguredLookupType()
		{
			object serialized = CreateProcessor().SerializeValue(new JsonSerializationDefinition(), new Dictionary<string, int> { { "a", 1 }, { "b", 2 } });

			Assert.IsInstanceOf<Dictionary<string, object>>(serialized);
			Dictionary<string, object> result = (Dictionary<string, object>)serialized;
			Assert.AreEqual(1, result["a"]);
			Assert.AreEqual(2, result["b"]);
		}

		[Test]
		public void KeysAndValuesAreSerializedFurther()
		{
			Dictionary<Fruit, Fruit> value = new Dictionary<Fruit, Fruit> { { Fruit.Pear, Fruit.Apple } };

			Dictionary<string, object> result = (Dictionary<string, object>)CreateProcessor().SerializeValue(new JsonSerializationDefinition(), value);

			// The enum key is serialized to its number, and converted to the string key type of the lookup.
			Assert.AreEqual(0, result["1"]);
		}

		[Test]
		public void KeysAreConvertedToTheKeyTypeOfTheTarget()
		{
			LookupProcessor processor = CreateProcessor();
			Dictionary<string, object> data = new Dictionary<string, object> { { "1", "one" }, { "2", "two" } };

			Dictionary<int, string> result = (Dictionary<int, string>)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(Dictionary<int, string>), data);

			Assert.AreEqual("one", result[1]);
			Assert.AreEqual("two", result[2]);
		}

		[Test]
		public void EnumKeysRoundTrip()
		{
			Dictionary<Fruit, int> value = new Dictionary<Fruit, int> { { Fruit.Apple, 1 }, { Fruit.Pear, 2 } };
			LookupProcessor processor = CreateProcessor();

			object serialized = processor.SerializeValue(new JsonSerializationDefinition(), value);
			Dictionary<Fruit, int> result = (Dictionary<Fruit, int>)processor.DeserializeValue(new JsonSerializationDefinition(), typeof(Dictionary<Fruit, int>), serialized);

			CollectionAssert.AreEquivalent(value, result);
		}

		[Test]
		public void NestedDictionariesRoundTrip()
		{
			Dictionary<string, Dictionary<string, int>> value = new Dictionary<string, Dictionary<string, int>>
			{
				{ "outer", new Dictionary<string, int> { { "inner", 5 } } },
				{ "empty", new Dictionary<string, int>() },
				{ "none", null }
			};
			LookupProcessor processor = CreateProcessor();

			object serialized = processor.SerializeValue(new JsonSerializationDefinition(), value);
			Dictionary<string, Dictionary<string, int>> result = (Dictionary<string, Dictionary<string, int>>)processor.DeserializeValue(new JsonSerializationDefinition(), value.GetType(), serialized);

			Assert.AreEqual(5, result["outer"]["inner"]);
			CollectionAssert.IsEmpty(result["empty"]);
			Assert.IsNull(result["none"]);
		}

		[Test]
		public void NullValueIntoValueTypeThrows()
		{
			Dictionary<string, object> data = new Dictionary<string, object> { { "a", null } };

			Assert.Throws<SerializationException>(() => CreateProcessor().DeserializeValue(new JsonSerializationDefinition(), typeof(Dictionary<string, int>), data));
		}

		[Test]
		public void DeserializingIntoAnExistingDictionaryReplacesItsContents([Values(false, true)] bool parallel)
		{
			Dictionary<string, int> target = new Dictionary<string, int> { { "removed", 1 }, { "replaced", 2 } };
			Dictionary<string, object> data = new Dictionary<string, object> { { "replaced", 20L }, { "added", 30L } };
			if (parallel)
			{
				for (int i = data.Count; i < ParallelProcessingExtensions.MinimumParallelItemCount; ++i)
				{
					data.Add($"extra{i}", (long)i);
				}
			}

			Assert.IsTrue(CreateProcessor(parallel).TryDeserialize(target, data, JsonContext));

			Assert.AreEqual(data.Count, target.Count);
			Assert.IsFalse(target.ContainsKey("removed"));
			Assert.AreEqual(20, target["replaced"]);
			Assert.AreEqual(30, target["added"]);
		}

		[Test]
		public void DeserializingAnEmptyLookupIntoAnExistingDictionaryEmptiesIt()
		{
			Dictionary<string, int> target = new Dictionary<string, int> { { "a", 1 } };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new Dictionary<string, object>(), JsonContext));

			CollectionAssert.IsEmpty(target);
		}

		[Test]
		public void DeserializingIntoAReadOnlyDictionaryThrows()
		{
			ReadOnlyDictionary<string, int> target = new ReadOnlyDictionary<string, int>(new Dictionary<string, int> { { "a", 1 } });

			Assert.Throws<SerializationException>(() => CreateProcessor().TryDeserialize(target, new Dictionary<string, object> { { "b", 2L } }, JsonContext));
			Assert.AreEqual(1, target["a"]);
		}

		[Test]
		public void DeserializingNullIntoAnExistingDictionaryLeavesItUntouched()
		{
			Dictionary<string, int> target = new Dictionary<string, int> { { "a", 1 } };

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, null, JsonContext));

			Assert.AreEqual(1, target.Count);
			Assert.AreEqual(1, target["a"]);
		}

		[Test]
		public void ParallelProcessingGivesTheSameResult()
		{
			Dictionary<string, int> value = Enumerable.Range(0, ParallelProcessingExtensions.MinimumParallelItemCount * 4).ToDictionary(i => $"key{i}", i => i);

			object sequential = CreateProcessor(false).SerializeValue(new JsonSerializationDefinition(), value);
			object parallel = CreateProcessor(true).SerializeValue(new JsonSerializationDefinition(), value);
			CollectionAssert.AreEqual(((IDictionary)sequential).Keys, ((IDictionary)parallel).Keys, "The entries are inserted in the same order.");
			CollectionAssert.AreEquivalent((IDictionary)sequential, (IDictionary)parallel);

			Dictionary<string, int> result = (Dictionary<string, int>)CreateProcessor(true).DeserializeValue(new JsonSerializationDefinition(), typeof(Dictionary<string, int>), parallel);
			CollectionAssert.AreEquivalent(value, result);
		}

		public class NoParameterlessConstructorDictionary : Dictionary<string, int>
		{
			public NoParameterlessConstructorDictionary(int capacity)
			: base(capacity)
			{ }
		}

		[TestCase(typeof(IDictionary<string, int>))]
		[TestCase(typeof(IReadOnlyDictionary<string, int>))]
		public void DictionaryInterfacesAreDeserializedAsDictionary(Type targetType)
		{
			LookupProcessor processor = CreateProcessor();
			Assert.IsTrue(processor.CanDeserialize(targetType, new Dictionary<string, object>(), new JsonSerializationDefinition()));

			object result = processor.DeserializeValue(new JsonSerializationDefinition(), targetType, new Dictionary<string, object> { { "a", 1L } });

			Assert.IsInstanceOf<Dictionary<string, int>>(result);
			Assert.AreEqual(1, ((Dictionary<string, int>)result)["a"]);
		}

		[Test]
		public void UntypedDictionaryInterfaceIsDeserializedAsDictionaryOfObjects()
		{
			object result = CreateProcessor().DeserializeValue(new JsonSerializationDefinition(), typeof(IDictionary), new Dictionary<string, object> { { "a", 1L } });

			Assert.IsInstanceOf<Dictionary<object, object>>(result);
			Assert.AreEqual(1L, ((IDictionary)result)["a"]);
		}

		[TestCase(typeof(ReadOnlyDictionary<string, int>))]
		[TestCase(typeof(NoParameterlessConstructorDictionary))]
		public void TargetsThatCantBeCreatedAreDeclined(Type targetType)
		{
			LookupProcessor processor = CreateProcessor();

			Assert.IsFalse(processor.CanDeserialize(targetType, new Dictionary<string, object>(), new JsonSerializationDefinition()));
			Assert.IsFalse(processor.TryDeserialize(targetType, new Dictionary<string, object> { { "a", 1L } }, JsonContext, out _), "Declined rather than failing to create it, so that another processor may handle it.");
		}

		[Test]
		public void ExistingTargetThatCantBeCreatedIsStillFilled()
		{
			NoParameterlessConstructorDictionary target = new NoParameterlessConstructorDictionary(1);

			Assert.IsTrue(CreateProcessor().TryDeserialize(target, new Dictionary<string, object> { { "a", 1L } }, JsonContext));

			Assert.AreEqual(1, target["a"]);
		}
	}
}
