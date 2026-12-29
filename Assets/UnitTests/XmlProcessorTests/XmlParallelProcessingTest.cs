using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlParallelProcessingTest
	{
		[XmlObject]
		public class PerfItem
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

		[XmlObject]
		public class PerfRoot
		{
			[XmlElement]
			public List<PerfItem> Items;

			[XmlElement]
			public Dictionary<string, PerfItem> Lookup;
		}

		/// <summary>
		/// Has enough members for its members to be processed in parallel.
		/// </summary>
		[XmlObject]
		public class WideObject
		{
			[XmlElement]
			public int F0, F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24, F25, F26, F27, F28, F29, F30, F31, F32, F33, F34, F35, F36, F37, F38, F39, F40, F41, F42, F43, F44, F45, F46, F47, F48, F49, F50, F51, F52, F53, F54, F55, F56, F57, F58, F59, F60, F61, F62, F63;
		}

		/// <summary>
		/// Has enough members for its members to be processed in parallel, which can hold null.
		/// </summary>
		[XmlObject]
		public class WideNullableObject
		{
			[XmlElement]
			public string F0, F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24, F25, F26, F27, F28, F29, F30, F31, F32, F33, F34, F35, F36, F37, F38, F39, F40, F41, F42, F43, F44, F45, F46, F47, F48, F49, F50, F51, F52, F53, F54, F55, F56, F57, F58, F59, F60, F61, F62, F63;
		}

		private static WideObject CreateWideObject()
		{
			WideObject result = new WideObject();
			foreach (System.Reflection.FieldInfo field in typeof(WideObject).GetFields())
			{
				field.SetValue(result, field.Name.GetHashCode());
			}

			return result;
		}

		private static PerfItem CreateItem(int id)
		{
			return new PerfItem
			{
				Id = id,
				Name = "Item" + id,
				Value = id * 0.5f,
				Tags = Enumerable.Range(id, 5).ToList(),
				Stats = new Dictionary<string, float> { { "hp", id }, { "mp", id * 2 }, { "xp", id * 3 } }
			};
		}

		private static List<int> CreateInts(int count) => Enumerable.Range(0, count).ToList();
		private static Dictionary<string, int> CreateIntLookup(int count) => Enumerable.Range(0, count).ToDictionary(i => "k" + i, i => i);
		private static List<PerfItem> CreateItems(int count) => Enumerable.Range(0, count).Select(CreateItem).ToList();
		private static Dictionary<string, PerfItem> CreateItemLookup(int count) => Enumerable.Range(0, count).ToDictionary(i => "k" + i, CreateItem);

		private static PerfRoot CreateRoot(int count)
		{
			return new PerfRoot
			{
				Items = CreateItems(count),
				Lookup = CreateItemLookup(count)
			};
		}

		private static string SerializeToString(object source, bool parallel)
		{
			return Serializer.Serialize<XElement>(source, new SerializationContext(new XmlSerializationDefinition(parallel))).ToString(SaveOptions.DisableFormatting);
		}

		[Test]
		public void ParallelListSerializationKeepsOrder()
		{
			List<int> source = CreateInts(1000);
			Assert.AreEqual(SerializeToString(source, false), SerializeToString(source, true));
		}

		[Test]
		public void ParallelDictionarySerializationKeepsOrder()
		{
			Dictionary<string, int> source = CreateIntLookup(1000);
			Assert.AreEqual(SerializeToString(source, false), SerializeToString(source, true));
		}

		[Test]
		public void ParallelNestedSerializationKeepsOrder()
		{
			PerfRoot source = CreateRoot(200);
			Assert.AreEqual(SerializeToString(source, false), SerializeToString(source, true));
		}

		[Test]
		public void ParallelWideObjectSerializationKeepsOrder()
		{
			WideObject source = CreateWideObject();
			Assert.AreEqual(SerializeToString(source, false), SerializeToString(source, true));
		}

		[Test]
		public void ParallelWideObjectDeserializationMatchesSequential()
		{
			XElement data = Serializer.Serialize<XElement>(CreateWideObject(), new SerializationContext(new XmlSerializationDefinition(false)));
			WideObject result = (WideObject)Serializer.Deserialize(typeof(WideObject), data, new SerializationContext(new XmlSerializationDefinition(true)));
			Assert.AreEqual(data.ToString(SaveOptions.DisableFormatting), SerializeToString(result, false));
		}

		[Test]
		public void ParallelDeserializationMatchesSequential()
		{
			XmlSerializationDefinition sequential = new XmlSerializationDefinition(false);
			XmlSerializationDefinition parallel = new XmlSerializationDefinition(true);
			XElement data = Serializer.Serialize<XElement>(CreateRoot(200), new SerializationContext(sequential));

			PerfRoot sequentialResult = (PerfRoot)Serializer.Deserialize(typeof(PerfRoot), data, new SerializationContext(sequential));
			PerfRoot parallelResult = (PerfRoot)Serializer.Deserialize(typeof(PerfRoot), data, new SerializationContext(parallel));

			Assert.AreEqual(SerializeToString(sequentialResult, false), SerializeToString(parallelResult, false));
		}

		[Test]
		public void ParallelObjectProcessingHandlesNullMembersAsSequentialProcessingDoes([Values(NullValueHandling.Include, NullValueHandling.Ignore)] NullValueHandling handling)
		{
			// Every even member has a value, every odd member is null.
			System.Reflection.FieldInfo[] fields = typeof(WideNullableObject).GetFields();
			WideNullableObject source = new WideNullableObject();
			foreach (System.Reflection.FieldInfo field in fields)
			{
				int index = int.Parse(field.Name.Substring(1));
				field.SetValue(source, ((index % 2) == 0) ? $"v{index}" : null);
			}

			XmlOptions sequential = new XmlOptions { SerializationDefinition = new XmlSerializationDefinition(false) { NullValueHandling = handling } };
			XmlOptions parallel = new XmlOptions { SerializationDefinition = new XmlSerializationDefinition(true) { NullValueHandling = handling } };

			string xml = XmlProcessor.Serialize(source, parallel);
			Assert.AreEqual(XmlProcessor.Serialize(source, sequential), xml);

			// Applied onto an existing object: a nil element clears its member, a missing one leaves it untouched.
			WideNullableObject target = new WideNullableObject();
			foreach (System.Reflection.FieldInfo field in fields)
			{
				field.SetValue(target, "old");
			}

			XmlProcessor.Deserialize(target, xml, parallel);

			string expectedForNull = (handling == NullValueHandling.Include) ? null : "old";
			foreach (System.Reflection.FieldInfo field in fields)
			{
				int index = int.Parse(field.Name.Substring(1));
				Assert.AreEqual(((index % 2) == 0) ? $"v{index}" : expectedForNull, field.GetValue(target), field.Name);
			}
		}

		/// <summary>
		/// Compares sequential and parallel processing times. Not part of the regular run: select it explicitly by name.
		/// The report is written as the test's result message.
		/// </summary>
		[Test, Explicit, Category("Performance")]
		public void ParallelProcessingTimings()
		{
			const int Runs = 5;
			StringBuilder report = new StringBuilder();
			report.AppendLine($"Median of {Runs} runs, in ms. {Environment.ProcessorCount} logical processors.");
			report.AppendLine($"{"Workload",-34}{"Ser seq",10}{"Ser par",10}{"Deser seq",11}{"Deser par",11}");

			Measure("List<int> x100000", CreateInts(100000));
			Measure("Dictionary<string,int> x50000", CreateIntLookup(50000));
			Measure("List<PerfItem> x10000", CreateItems(10000));
			Measure("Dictionary<string,PerfItem> x10000", CreateItemLookup(10000));
			Measure("PerfRoot 2x2000 (nested)", CreateRoot(2000));
			Measure("List<PerfItem> x100", CreateItems(100));
			Measure("Dictionary<string,int> x100", CreateIntLookup(100));

			Assert.Pass(report.ToString());

			void Measure(string name, object source)
			{
				Type type = source.GetType();
				XmlSerializationDefinition sequential = new XmlSerializationDefinition(false);
				XmlSerializationDefinition parallel = new XmlSerializationDefinition(true);
				XElement data = Serializer.Serialize<XElement>(source, new SerializationContext(sequential));

				double serializeSequential = Time(() => Serializer.Serialize<XElement>(source, new SerializationContext(sequential)));
				double serializeParallel = Time(() => Serializer.Serialize<XElement>(source, new SerializationContext(parallel)));
				double deserializeSequential = Time(() => Serializer.Deserialize(type, data, new SerializationContext(sequential)));
				double deserializeParallel = Time(() => Serializer.Deserialize(type, data, new SerializationContext(parallel)));

				report.AppendLine($"{name,-34}{serializeSequential,10:F1}{serializeParallel,10:F1}{deserializeSequential,11:F1}{deserializeParallel,11:F1}");
			}

			double Time(Action action)
			{
				action();   // Warm-up, also fills the reflection caches.
				double[] timings = new double[Runs];
				for (int i = 0; i < Runs; i++)
				{
					GC.Collect();
					GC.WaitForPendingFinalizers();
					Stopwatch stopwatch = Stopwatch.StartNew();
					action();
					timings[i] = stopwatch.Elapsed.TotalMilliseconds;
				}

				Array.Sort(timings);
				return timings[Runs / 2];
			}
		}
	}
}
