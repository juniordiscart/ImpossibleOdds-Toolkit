using System;
using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace Tests
{
	/// <summary>
	/// Guards the number of allocations made while (de)serializing, so that savings aren't lost again unnoticed.
	/// The limits are the counts measured on Unity's Mono runtime: lower them when a change saves allocations.
	/// They count allocations, not bytes, because Unity's Mono runtime can't report the number of bytes allocated per thread.
	/// </summary>
	public class XmlAllocationTest
	{
		[XmlObject]
		public class Item
		{
			[XmlAttribute]
			public int Id;

			[XmlElement]
			public string Name;

			[XmlElement]
			public float Value;

			[XmlElement]
			public List<int> Tags;

			[XmlElement]
			public Dictionary<string, float> Stats;
		}

		private static readonly Recorder GcAllocRecorder = Recorder.Get("GC.Alloc");

		private XmlSerializationDefinition definition;
		private Item item;
		private XElement itemElement;

		[SetUp]
		public void SetUp()
		{
			definition = new XmlSerializationDefinition();
			item = new Item
			{
				Id = 1,
				Name = "Item",
				Value = 0.5f,
				Tags = new List<int> { 1, 2, 3, 4, 5 },
				Stats = new Dictionary<string, float> { { "hp", 1f }, { "mp", 2f }, { "xp", 3f } }
			};

			itemElement = (XElement)Serializer.Serialize(item, new SerializationContext(definition));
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
			// Elements with child elements are handed to the processors as they are, plain value elements as their text.
			(Type targetType, object data)[] cases =
			{
				(typeof(Item), itemElement),
				(typeof(List<int>), itemElement.Element(nameof(Item.Tags))),
				(typeof(Dictionary<string, float>), itemElement.Element(nameof(Item.Stats))),
				(typeof(float), itemElement.Element(nameof(Item.Value)).Value),
				(typeof(string), itemElement.Element(nameof(Item.Name)).Value)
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
		public void SerializingAnObjectToElements()
		{
			Assert.That(CountAllocations(() => Serializer.Serialize(item, new SerializationContext(definition))), Is.LessThanOrEqualTo(42));
		}

		[Test]
		public void DeserializingElementsToAnObject()
		{
			Assert.That(CountAllocations(() => Serializer.Deserialize(typeof(Item), itemElement, new SerializationContext(definition))), Is.LessThanOrEqualTo(31));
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
