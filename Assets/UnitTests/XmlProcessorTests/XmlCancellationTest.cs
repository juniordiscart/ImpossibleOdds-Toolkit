using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ImpossibleOdds.Xml;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Tests
{
	public class XmlCancellationTest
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

		[XmlObject]
		public class CancelItem
		{
			[XmlElement]
			public int Id;

			[OnXmlSerializing]
			private void OnSerializing()
			{
				Probe.Hit();
			}

			[OnXmlDeserialized]
			private void OnDeserialized()
			{
				Probe.Hit();
			}
		}

		[XmlObject]
		public class CancelRoot
		{
			[XmlElement]
			public List<CancelItem> Items;
		}

		private static XmlOptions Options(bool parallel)
		{
			return new XmlOptions { SerializationDefinition = new XmlSerializationDefinition(parallel) };
		}

		private static CancelRoot CreateRoot()
		{
			return new CancelRoot { Items = Enumerable.Range(0, ItemCount).Select(i => new CancelItem { Id = i }).ToList() };
		}

		private static void AssertCancelled(Task task)
		{
			// Catch rather than Throws: awaiting a cancelled task throws either the original OperationCanceledException or a TaskCanceledException,
			// a sub-type of it, depending on how the task was cancelled. The contract only promises an OperationCanceledException.
			Assert.Catch<OperationCanceledException>(() => task.GetAwaiter().GetResult());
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

			AssertCancelled(XmlProcessor.SerializeAsync(CreateRoot(), Options(false), source.Token));
			Assert.AreEqual(0, Probe.count);
		}

		[Test]
		public void CancellingDuringSerializationStops([Values(false, true)] bool parallel)
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			Probe.Reset(source, CancelAt);

			AssertCancelled(XmlProcessor.SerializeAsync(CreateRoot(), Options(parallel), source.Token));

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
			string xml = XmlProcessor.Serialize(CreateRoot(), Options(false));

			using CancellationTokenSource source = new CancellationTokenSource();
			Probe.Reset(source, CancelAt);

			AssertCancelled(XmlProcessor.DeserializeAsync<CancelRoot>(xml, Options(parallel), source.Token));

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
		public void UncancelledCallMatchesSynchronousResult([Values(false, true)] bool parallel)
		{
			CancelRoot source = CreateRoot();
			string expected = XmlProcessor.Serialize(source, Options(false));

			using CancellationTokenSource tokenSource = new CancellationTokenSource();
			Assert.AreEqual(expected, XmlProcessor.SerializeAsync(source, Options(parallel), tokenSource.Token).GetAwaiter().GetResult());

			CancelRoot result = XmlProcessor.DeserializeAsync<CancelRoot>(expected, Options(parallel), tokenSource.Token).GetAwaiter().GetResult();
			Assert.AreEqual(expected, XmlProcessor.Serialize(result, Options(false)));
		}
	}
}
