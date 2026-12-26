using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using ImpossibleOdds.Json;
using NUnit.Framework;

namespace Tests
{
	public class JsonParallelProcessingTest
	{
		[JsonObject]
		public class PerfItem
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

		[JsonObject]
		public class PerfRoot
		{
			[JsonField]
			public List<PerfItem> Items;

			[JsonField]
			public Dictionary<string, PerfItem> Lookup;
		}

		/// <summary>
		/// Has enough members for its members to be processed in parallel.
		/// </summary>
		[JsonObject]
		public class WideObject
		{
			[JsonField]
			public int F0, F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24, F25, F26, F27, F28, F29, F30, F31, F32, F33, F34, F35, F36, F37, F38, F39, F40, F41, F42, F43, F44, F45, F46, F47, F48, F49, F50, F51, F52, F53, F54, F55, F56, F57, F58, F59, F60, F61, F62, F63;
		}

		/// <summary>
		/// Has enough members for its members to be processed in parallel, serialized as an array.
		/// </summary>
		[JsonArray]
		public class WideSequenceObject
		{
			[JsonIndex(0)]
			public int S0;

			[JsonIndex(1)]
			public int S1;

			[JsonIndex(2)]
			public int S2;

			[JsonIndex(3)]
			public int S3;

			[JsonIndex(4)]
			public int S4;

			[JsonIndex(5)]
			public int S5;

			[JsonIndex(6)]
			public int S6;

			[JsonIndex(7)]
			public int S7;

			[JsonIndex(8)]
			public int S8;

			[JsonIndex(9)]
			public int S9;

			[JsonIndex(10)]
			public int S10;

			[JsonIndex(11)]
			public int S11;

			[JsonIndex(12)]
			public int S12;

			[JsonIndex(13)]
			public int S13;

			[JsonIndex(14)]
			public int S14;

			[JsonIndex(15)]
			public int S15;

			[JsonIndex(16)]
			public int S16;

			[JsonIndex(17)]
			public int S17;

			[JsonIndex(18)]
			public int S18;

			[JsonIndex(19)]
			public int S19;

			[JsonIndex(20)]
			public int S20;

			[JsonIndex(21)]
			public int S21;

			[JsonIndex(22)]
			public int S22;

			[JsonIndex(23)]
			public int S23;

			[JsonIndex(24)]
			public int S24;

			[JsonIndex(25)]
			public int S25;

			[JsonIndex(26)]
			public int S26;

			[JsonIndex(27)]
			public int S27;

			[JsonIndex(28)]
			public int S28;

			[JsonIndex(29)]
			public int S29;

			[JsonIndex(30)]
			public int S30;

			[JsonIndex(31)]
			public int S31;

			[JsonIndex(32)]
			public int S32;

			[JsonIndex(33)]
			public int S33;

			[JsonIndex(34)]
			public int S34;

			[JsonIndex(35)]
			public int S35;

			[JsonIndex(36)]
			public int S36;

			[JsonIndex(37)]
			public int S37;

			[JsonIndex(38)]
			public int S38;

			[JsonIndex(39)]
			public int S39;

			[JsonIndex(40)]
			public int S40;

			[JsonIndex(41)]
			public int S41;

			[JsonIndex(42)]
			public int S42;

			[JsonIndex(43)]
			public int S43;

			[JsonIndex(44)]
			public int S44;

			[JsonIndex(45)]
			public int S45;

			[JsonIndex(46)]
			public int S46;

			[JsonIndex(47)]
			public int S47;

			[JsonIndex(48)]
			public int S48;

			[JsonIndex(49)]
			public int S49;

			[JsonIndex(50)]
			public int S50;

			[JsonIndex(51)]
			public int S51;

			[JsonIndex(52)]
			public int S52;

			[JsonIndex(53)]
			public int S53;

			[JsonIndex(54)]
			public int S54;

			[JsonIndex(55)]
			public int S55;

			[JsonIndex(56)]
			public int S56;

			[JsonIndex(57)]
			public int S57;

			[JsonIndex(58)]
			public int S58;

			[JsonIndex(59)]
			public int S59;

			[JsonIndex(60)]
			public int S60;

			[JsonIndex(61)]
			public int S61;

			[JsonIndex(62)]
			public int S62;

			[JsonIndex(63)]
			public int S63;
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

		private static T Fill<T>(T target)
		{
			foreach (System.Reflection.FieldInfo field in typeof(T).GetFields())
			{
				field.SetValue(target, field.Name.GetHashCode());
			}

			return target;
		}

		private static JsonOptions Options(bool parallel)
		{
			return new JsonOptions { SerializationDefinition = new JsonSerializationDefinition(parallel) };
		}

		private static void AssertSameOutput(object source)
		{
			Assert.AreEqual(JsonProcessor.Serialize(source, Options(false)), JsonProcessor.Serialize(source, Options(true)));
		}

		private static void AssertSameDeserialization<T>(T source)
		{
			string json = JsonProcessor.Serialize(source, Options(false));
			T sequentialResult = JsonProcessor.Deserialize<T>(json, Options(false));
			T parallelResult = JsonProcessor.Deserialize<T>(json, Options(true));
			Assert.AreEqual(json, JsonProcessor.Serialize(sequentialResult, Options(false)));
			Assert.AreEqual(json, JsonProcessor.Serialize(parallelResult, Options(false)));
		}

		[Test]
		public void ParallelListSerializationKeepsOrder()
		{
			AssertSameOutput(CreateInts(1000));
		}

		[Test]
		public void ParallelDictionarySerializationKeepsOrder()
		{
			AssertSameOutput(CreateIntLookup(1000));
		}

		[Test]
		public void ParallelNestedSerializationKeepsOrder()
		{
			AssertSameOutput(CreateRoot(200));
		}

		[Test]
		public void ParallelWideObjectSerializationKeepsOrder()
		{
			AssertSameOutput(Fill(new WideObject()));
		}

		[Test]
		public void ParallelWideSequenceObjectSerializationKeepsOrder()
		{
			AssertSameOutput(Fill(new WideSequenceObject()));
		}

		[Test]
		public void ParallelDeserializationMatchesSequential()
		{
			AssertSameDeserialization(CreateRoot(200));
			AssertSameDeserialization(Fill(new WideObject()));
			AssertSameDeserialization(Fill(new WideSequenceObject()));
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
			report.AppendLine($"JSON. Median of {Runs} runs, in ms. {Environment.ProcessorCount} logical processors.");
			report.AppendLine($"{"Workload",-34}{"Ser seq",10}{"Ser par",10}{"Deser seq",11}{"Deser par",11}");

			Measure("List<int> x100000", CreateInts(100000));
			Measure("Dictionary<string,int> x50000", CreateIntLookup(50000));
			Measure("List<PerfItem> x10000", CreateItems(10000));
			Measure("Dictionary<string,PerfItem> x10000", CreateItemLookup(10000));
			Measure("PerfRoot 2x2000 (nested)", CreateRoot(2000));
			Measure("List<WideObject> x1000", Enumerable.Range(0, 1000).Select(_ => Fill(new WideObject())).ToList());

			Assert.Pass(report.ToString());

			void Measure(string name, object source)
			{
				Type type = source.GetType();
				JsonOptions sequential = Options(false);
				JsonOptions parallel = Options(true);
				string json = JsonProcessor.Serialize(source, sequential);

				double serializeSequential = Time(() => JsonProcessor.Serialize(source, sequential));
				double serializeParallel = Time(() => JsonProcessor.Serialize(source, parallel));
				double deserializeSequential = Time(() => JsonProcessor.Deserialize(type, json, sequential));
				double deserializeParallel = Time(() => JsonProcessor.Deserialize(type, json, parallel));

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
