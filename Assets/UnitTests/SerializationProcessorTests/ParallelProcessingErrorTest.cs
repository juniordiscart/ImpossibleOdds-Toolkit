using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests that a failure while processing in parallel throws the same exception as when processing sequentially:
	/// unwrapped rather than in an AggregateException, and the one of the lowest failing index.
	/// </summary>
	public class ParallelProcessingErrorTest
	{
		public class Unmarked
		{ }

		[JsonObject]
		public class Holder
		{
			[JsonField]
			public List<object> Items;
		}

		private const int ItemCount = ParallelProcessingExtensions.MinimumParallelItemCount * 16;
		private const int Runs = 20;

		private static readonly ParallelProcessingFeature Parallel = new ParallelProcessingFeature { Enabled = true };
		private static readonly ParallelProcessingFeature Sequential = new ParallelProcessingFeature { Enabled = false };

		private static SerializationContext Context => new SerializationContext(new JsonSerializationDefinition());

		[Test]
		public void FailureIsRethrownUnwrapped()
		{
			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Parallel.ProcessIndices(Context, ItemCount, (index, _) =>
			{
				if (index == ItemCount / 2)
				{
					throw new InvalidOperationException("failure");
				}
			}));

			Assert.AreEqual("failure", exception.Message);
			StringAssert.Contains(nameof(FailureIsRethrownUnwrapped), exception.StackTrace, "The original stack trace is kept.");
		}

		[Test]
		public void FailureOfTheLowestIndexIsReported([Values(1, 200, 777)] int firstFailure)
		{
			for (int run = 0; run < Runs; ++run)
			{
				InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Parallel.ProcessIndices(Context, ItemCount, (index, _) =>
				{
					// Every index from the first failure on fails, so later blocks fail as well, and may fail first.
					if (index >= firstFailure)
					{
						throw new InvalidOperationException(index.ToString());
					}
				}));

				Assert.AreEqual(firstFailure.ToString(), exception.Message, $"Run {run}");
			}
		}

		[Test]
		public void IndicesBeforeTheFailureAreProcessed()
		{
			int failingIndex = ItemCount - 10;
			bool[] processed = new bool[ItemCount];

			Assert.Throws<InvalidOperationException>(() => Parallel.ProcessIndices(Context, ItemCount, (index, _) =>
			{
				if (index == failingIndex)
				{
					throw new InvalidOperationException();
				}

				processed[index] = true;
			}));

			Assert.IsTrue(processed.Take(failingIndex).All(p => p));
		}

		[Test]
		public void CancellationStillThrowsOperationCanceled()
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			source.Cancel();
			SerializationContext context = new SerializationContext(new JsonSerializationDefinition(), source.Token);

			Assert.Throws<OperationCanceledException>(() => Parallel.ProcessIndices(context, ItemCount, (index, workerContext) => workerContext.CancellationToken.ThrowIfCancellationRequested()));
		}

		[Test]
		public void ParallelAndSequentialDeserializationThrowTheSameException()
		{
			List<object> data = Enumerable.Range(0, ItemCount).Select(i => (object)(long)i).ToList();
			data[300] = 1.5;
			data[700] = 2.5;

			SerializationException sequential = Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(List<int>), data, new SerializationContext(new JsonSerializationDefinition(false))));
			SerializationException parallel = Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(List<int>), data, new SerializationContext(new JsonSerializationDefinition(true))));

			Assert.AreEqual(sequential.Message, parallel.Message, "Both report the failure of the first invalid entry.");
		}

		[Test]
		public void JsonPassesTheExceptionOfAParallelFailureThrough()
		{
			Holder holder = new Holder { Items = Enumerable.Range(0, ItemCount).Select(i => (object)i).ToList() };
			holder.Items[100] = new Unmarked();

			SerializationException exception = Assert.Throws<SerializationException>(() => JsonProcessor.Serialize(holder, new JsonOptions { SerializationDefinition = new JsonSerializationDefinition(true) }));

			StringAssert.Contains(nameof(Unmarked), exception.Message);
		}

		[Test]
		public void SequentialProcessingIsUnchanged()
		{
			InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Sequential.ProcessIndices(Context, ItemCount, (index, _) =>
			{
				if (index >= 5)
				{
					throw new InvalidOperationException(index.ToString());
				}
			}));

			Assert.AreEqual("5", exception.Message);
		}
	}
}
