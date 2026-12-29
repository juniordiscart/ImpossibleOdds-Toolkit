using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Tests
{
	public class JsonCancellationTest
	{
		private const int ItemCount = 1000;
		private const int CancelAt = 10;

		/// <summary>
		/// Counts the items that were processed and cancels the token once a given number is reached.
		/// </summary>
		private static class Probe
		{
			public static CancellationTokenSource source;
			public static int cancelAt;
			public static int count;

			public static void Reset(CancellationTokenSource tokenSource, int cancelAtCount)
			{
				source = tokenSource;
				cancelAt = cancelAtCount;
				count = 0;
			}

			public static void Hit()
			{
				if ((Interlocked.Increment(ref count) == cancelAt) && (source != null))
				{
					source.Cancel();
				}
			}
		}

		[JsonObject]
		public class CancelItem
		{
			[JsonField]
			public int Id;

			[OnJsonSerializing]
			private void OnSerializing()
			{
				Probe.Hit();
			}

			[OnJsonDeserialized]
			private void OnDeserialized()
			{
				Probe.Hit();
			}
		}

		[JsonObject]
		public class CancelRoot
		{
			[JsonField]
			public List<CancelItem> Items;
		}

		// Serialized by its numeric value, so the enum processor serializes the underlying value through the serializer again.
		public enum NumericEnum
		{
			A,
			B
		}

		/// <summary>
		/// Cancels the token after a number of characters has been written.
		/// </summary>
		private class CancellingTextWriter : StringWriter
		{
			private readonly CancellationTokenSource source;
			private readonly int cancelAfter;

			public CancellingTextWriter(CancellationTokenSource source, int cancelAfter)
			{
				this.source = source;
				this.cancelAfter = cancelAfter;
			}

			public override void Write(char value)
			{
				base.Write(value);
				CheckLength();
			}

			public override void Write(string value)
			{
				base.Write(value);
				CheckLength();
			}

			private void CheckLength()
			{
				if (GetStringBuilder().Length >= cancelAfter)
				{
					source.Cancel();
				}
			}
		}

		/// <summary>
		/// Cancels the token after a number of characters has been read.
		/// </summary>
		private class CancellingTextReader : StringReader
		{
			private readonly CancellationTokenSource source;
			private readonly int cancelAfter;

			public int CharactersRead { get; private set; }

			public CancellingTextReader(string text, CancellationTokenSource source, int cancelAfter)
				: base(text)
			{
				this.source = source;
				this.cancelAfter = cancelAfter;
			}

			public override int Read()
			{
				int result = base.Read();
				if (result >= 0)
				{
					CharactersRead++;
					if (CharactersRead == cancelAfter)
					{
						source.Cancel();
					}
				}

				return result;
			}
		}

		private static JsonOptions Options(bool parallel)
		{
			return new JsonOptions { SerializationDefinition = new JsonSerializationDefinition(parallel) };
		}

		private static CancelRoot CreateRoot()
		{
			return new CancelRoot { Items = Enumerable.Range(0, ItemCount).Select(i => new CancelItem { Id = i }).ToList() };
		}

		private static void AssertCancelled(Task task)
		{
			// Awaiting a cancelled task rethrows the OperationCanceledException that cancelled it, or throws a TaskCanceledException
			// when the task never started. Both are the OperationCanceledException the documentation promises.
			Assert.Throws(Is.InstanceOf<OperationCanceledException>(), () => task.GetAwaiter().GetResult());
			Assert.IsTrue(task.IsCanceled, $"The task should be cancelled, but its status is {task.Status}.");
		}

		[TearDown]
		public void TearDown()
		{
			Probe.Reset(null, -1);
		}

		[Test]
		public void AlreadyCancelledTokenDoesNotStart()
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			source.Cancel();
			Probe.Reset(null, -1);

			AssertCancelled(JsonProcessor.SerializeAsync(CreateRoot(), Options(false), source.Token));
			Assert.AreEqual(0, Probe.count);
		}

		[Test]
		public void CancellingDuringSerializationStops([Values(false, true)] bool parallel)
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			Probe.Reset(source, CancelAt);

			AssertCancelled(JsonProcessor.SerializeAsync(CreateRoot(), Options(parallel), source.Token));

			if (parallel)
			{
				Assert.Less(Probe.count, ItemCount);
			}
			else
			{
				Assert.AreEqual(CancelAt, Probe.count);
			}

			// Cancelling is not an error, so nothing is logged.
			LogAssert.NoUnexpectedReceived();
		}

		[Test]
		public void CancellingDuringDeserializationStops([Values(false, true)] bool parallel)
		{
			string json = JsonProcessor.Serialize(CreateRoot(), Options(false));

			using CancellationTokenSource source = new CancellationTokenSource();
			Probe.Reset(source, CancelAt);

			AssertCancelled(JsonProcessor.DeserializeAsync<CancelRoot>(json, Options(parallel), source.Token));

			if (parallel)
			{
				Assert.Less(Probe.count, ItemCount);
			}
			else
			{
				Assert.AreEqual(CancelAt, Probe.count);
			}
		}

		[Test]
		public void CancellingDuringWritingStops()
		{
			List<int> values = Enumerable.Range(0, 100000).ToList();
			int fullLength = JsonProcessor.Serialize(values).Length;

			using CancellationTokenSource source = new CancellationTokenSource();
			using CancellingTextWriter writer = new CancellingTextWriter(source, 1000);

			AssertCancelled(JsonProcessor.SerializeAsync(values, writer, null, source.Token));
			Assert.Less(writer.GetStringBuilder().Length, fullLength / 2);
		}

		[Test]
		public void CancellingDuringParsingStops()
		{
			string json = JsonProcessor.Serialize(Enumerable.Range(0, 100000).ToList());

			using CancellationTokenSource source = new CancellationTokenSource();
			using CancellingTextReader reader = new CancellingTextReader(json, source, 1000);

			AssertCancelled(JsonProcessor.DeserializeAsync(reader, null, source.Token));
			Assert.Less(reader.CharactersRead, json.Length / 2);
		}

		[Test]
		public void EnumProcessorLetsCancellationThrough()
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			source.Cancel();
			JsonSerializationDefinition definition = new JsonSerializationDefinition();
			EnumProcessor processor = new EnumProcessor();

			// The processor is called directly, so the check happens in its nested call to the serializer.
			Assert.Throws<OperationCanceledException>(() => processor.TrySerialize(NumericEnum.B, new SerializationContext(definition, source.Token), out _));
		}

		[Test]
		public void UncancelledCallMatchesSynchronousResult([Values(false, true)] bool parallel)
		{
			CancelRoot source = CreateRoot();
			string expected = JsonProcessor.Serialize(source, Options(false));

			using CancellationTokenSource tokenSource = new CancellationTokenSource();
			Assert.AreEqual(expected, JsonProcessor.SerializeAsync(source, Options(parallel), tokenSource.Token).GetAwaiter().GetResult());

			CancelRoot result = JsonProcessor.DeserializeAsync<CancelRoot>(expected, Options(parallel), tokenSource.Token).GetAwaiter().GetResult();
			Assert.AreEqual(expected, JsonProcessor.Serialize(result, Options(false)));
		}

		[Test]
		public void CancelledCallsDoNotAffectLaterCalls()
		{
			// Cancel a number of calls on the thread pool, so that its threads have run a cancelled scope.
			for (int i = 0; i < 20; ++i)
			{
				using CancellationTokenSource source = new CancellationTokenSource();
				Probe.Reset(source, CancelAt);
				AssertCancelled(JsonProcessor.SerializeAsync(CreateRoot(), Options(i % 2 == 0), source.Token));
			}

			Probe.Reset(null, -1);
			string expected = JsonProcessor.Serialize(CreateRoot(), Options(false));

			Task<string>[] tasks = Enumerable.Range(0, 20).Select(i => JsonProcessor.SerializeAsync(CreateRoot(), Options(i % 2 == 0))).ToArray();
			foreach (Task<string> task in tasks)
			{
				Assert.AreEqual(expected, task.GetAwaiter().GetResult());
			}

			// The synchronous API on this thread isn't affected either.
			Assert.AreEqual(expected, JsonProcessor.Serialize(CreateRoot(), Options(false)));
		}
	}
}
