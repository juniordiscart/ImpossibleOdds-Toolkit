using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace Tests
{
	/// <summary>
	/// Guards the number of allocations made while (de)serializing, so that savings aren't lost again unnoticed.
	/// The limits are the counts measured on Unity's Mono runtime: lower them when a change saves allocations.
	/// They count allocations, not bytes, because Unity's Mono runtime can't report the number of bytes allocated per thread.
	/// </summary>
	public class JsonAllocationTest
	{
		[JsonObject]
		public class Item
		{
			[JsonField]
			public int Id;

			[JsonField]
			public string Name;

			[JsonField]
			public float Value;

			[JsonField]
			public List<int> Tags;

			[JsonField]
			public Dictionary<string, float> Stats;
		}

		private static readonly Recorder GcAllocRecorder = Recorder.Get("GC.Alloc");

		private JsonSerializationDefinition definition;
		private Item item;
		private IDictionary itemData;
		private string itemJson;

		[SetUp]
		public void SetUp()
		{
			definition = new JsonSerializationDefinition();
			item = new Item
			{
				Id = 1,
				Name = "Item",
				Value = 0.5f,
				Tags = new List<int> { 1, 2, 3, 4, 5 },
				Stats = new Dictionary<string, float> { { "hp", 1f }, { "mp", 2f }, { "xp", 3f } }
			};

			itemJson = JsonProcessor.Serialize(item);
			itemData = (IDictionary)JsonProcessor.Deserialize(itemJson);
		}

		private const string CanSerializeMethod = "CanSerialize";
		private const string CanDeserializeMethod = "CanDeserialize";

		/// <summary>
		/// The check of the processor, e.g. CanSerialize, which each processor has, but isn't part of the processor interface.
		/// The delegate is created before counting, so that only the check itself is counted.
		/// </summary>
		private static TDelegate GetCheck<TDelegate>(object processor, string methodName)
			where TDelegate : Delegate
		{
			return (TDelegate)Delegate.CreateDelegate(typeof(TDelegate), processor, methodName);
		}

		[Test]
		public void CheckingWhetherAProcessorCanSerializeAValueDoesNotAllocate()
		{
			object[] values = { item, item.Tags, item.Stats, item.Id, item.Value, item.Name };
			List<string> allocatingChecks = new List<string>();

			foreach (ISerializationProcessor processor in definition.SerializationProcessors)
			{
				foreach (object value in values)
				{
					Func<object, ISerializationDefinition, bool> canSerialize = GetCheck<Func<object, ISerializationDefinition, bool>>(processor, CanSerializeMethod);
					int allocations = CountAllocations(() => canSerialize(value, definition));
					if (allocations > 0)
					{
						allocatingChecks.Add($"{processor.GetType().Name}.{CanSerializeMethod}({value.GetType().Name}): {allocations}");
					}
				}
			}

			Assert.That(allocatingChecks, Is.Empty, string.Join("\n", allocatingChecks));
		}

		[Test]
		public void CheckingWhetherAProcessorCanDeserializeDataDoesNotAllocate()
		{
			(Type targetType, object data)[] cases =
			{
				(typeof(Item), itemData),
				(typeof(List<int>), itemData[nameof(Item.Tags)]),
				(typeof(Dictionary<string, float>), itemData[nameof(Item.Stats)]),
				(typeof(int), itemData[nameof(Item.Id)]),
				(typeof(float), itemData[nameof(Item.Value)]),
				(typeof(string), itemData[nameof(Item.Name)])
			};
			List<string> allocatingChecks = new List<string>();

			foreach (IDeserializationProcessor processor in definition.DeserializationProcessors)
			{
				foreach ((Type targetType, object data) in cases)
				{
					Func<Type, object, ISerializationDefinition, bool> canDeserialize = GetCheck<Func<Type, object, ISerializationDefinition, bool>>(processor, CanDeserializeMethod);
					int allocations = CountAllocations(() => canDeserialize(targetType, data, definition));
					if (allocations > 0)
					{
						allocatingChecks.Add($"{processor.GetType().Name}.{CanDeserializeMethod}({targetType.Name}): {allocations}");
					}
				}
			}

			Assert.That(allocatingChecks, Is.Empty, string.Join("\n", allocatingChecks));
		}

		[Test]
		public void SerializingAnObjectToData()
		{
			Assert.That(CountAllocations(() => Serializer.Serialize(item, new SerializationContext(definition))), Is.LessThanOrEqualTo(22));
		}

		[Test]
		public void DeserializingDataToAnObject()
		{
			Assert.That(CountAllocations(() => Serializer.Deserialize(typeof(Item), itemData, new SerializationContext(definition))), Is.LessThanOrEqualTo(17));
		}

		[Test]
		public void WritingDataAsText()
		{
			// The text is written to a writer that discards it, so that only the allocations of the writing itself are counted.
			JsonOptions options = new JsonOptions { CompactOutput = true };
			Assert.That(CountAllocations(() => JsonProcessor.Serialize(itemData, TextWriter.Null, options)), Is.LessThanOrEqualTo(12));
		}

		[Test]
		public void WritingNestedListsDoesNotAllocate([Values] bool compactOutput)
		{
			// Neither entering the lists nor indenting their contents should allocate.
			List<object> nestedLists = new List<object> { new List<object> { new List<object> { null, null }, new List<object>() } };
			JsonOptions options = new JsonOptions { CompactOutput = compactOutput };

			Assert.That(CountAllocations(() => JsonProcessor.Serialize(nestedLists, TextWriter.Null, options)), Is.Zero);
		}

		[Test]
		public void ReadingTextToData()
		{
			Assert.That(CountAllocations(() => JsonProcessor.Deserialize(itemJson)), Is.LessThanOrEqualTo(34));
		}

		[Test]
		public void ReadingBooleansDoesNotAllocate()
		{
			// Reading a list allocates the reader, the list and its storage, whatever its values.
			string trueValues = "[" + string.Join(",", Enumerable.Repeat("true", 16)) + "]";
			string nullValues = "[" + string.Join(",", Enumerable.Repeat("null", 16)) + "]";

			int booleanAllocations = CountAllocations(() => JsonProcessor.Deserialize(trueValues));
			int nullAllocations = CountAllocations(() => JsonProcessor.Deserialize(nullValues));

			Assert.That(booleanAllocations, Is.EqualTo(nullAllocations));
		}

		[TestCase("7")]
		[TestCase("-2147483648")]
		[TestCase("9223372036854775807")]
		[TestCase("18446744073709551615")]
		public void ReadingAnIntegerOnlyAllocatesItsValue(string integer)
		{
			// Integers are parsed without creating a string for their text: each one only allocates its boxed value.
			// Reading a document has costs of its own, such as the list's storage and growing the reader's buffer for long numbers.
			// These cancel out by comparing what 16 more values cost, for integers and for nulls.
			const int Count = 16;

			int integerAllocations = CountAllocationsPerExtraValues(integer, Count);
			int nullAllocations = CountAllocationsPerExtraValues("null", Count);

			Assert.That(integerAllocations, Is.EqualTo(nullAllocations + Count));
		}

		/// <summary>
		/// Counts how many more allocations a list of twice the number of values takes to read.
		/// </summary>
		private static int CountAllocationsPerExtraValues(string value, int count)
		{
			string values = "[" + string.Join(",", Enumerable.Repeat(value, count)) + "]";
			string twiceTheValues = "[" + string.Join(",", Enumerable.Repeat(value, count * 2)) + "]";
			return CountAllocations(() => JsonProcessor.Deserialize(twiceTheValues)) - CountAllocations(() => JsonProcessor.Deserialize(values));
		}

		[Test]
		public void SkippedMembersAreNotRead()
		{
			// Deserializing onto an object only reads the members it defines. The others are skipped without being kept,
			// so they allocate nothing, however much data they hold. Both texts have the same keys, which are read either way.
			Item target = new Item();
			string smallUnknownValue = "{\"Unknown\":0,\"Id\":1}";
			string largeUnknownValue = "{\"Unknown\":[\"a\",\"some longer text\",{\"x\":[1.5,true,null,{\"y\":\"z\"}]},[[],[]],-1e5],\"Id\":1}";

			int smallAllocations = CountAllocations(() => JsonProcessor.Deserialize(target, smallUnknownValue));
			int largeAllocations = CountAllocations(() => JsonProcessor.Deserialize(target, largeUnknownValue));

			Assert.That(largeAllocations, Is.EqualTo(smallAllocations));
		}

		/// <summary>
		/// Counts the allocations made on the current thread while running the action once.
		/// It runs once beforehand, so that the allocations of filling the caches aren't counted.
		/// The Editor occasionally allocates on the same thread in between, so the lowest of a few counts is kept:
		/// the allocations of the action itself are made every time.
		/// </summary>
		private static int CountAllocations(Action action)
		{
			action();

			int lowestCount = int.MaxValue;
			for (int attempt = 0; attempt < 3; ++attempt)
			{
				GcAllocRecorder.enabled = false;
				GcAllocRecorder.FilterToCurrentThread();
				GcAllocRecorder.enabled = true;
				action();
				GcAllocRecorder.enabled = false;
				GcAllocRecorder.CollectFromAllThreads();

				lowestCount = Math.Min(lowestCount, GcAllocRecorder.sampleBlockCount);
			}

			return lowestCount;
		}
	}
}
