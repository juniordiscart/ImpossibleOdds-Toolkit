using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

namespace ImpossibleOdds.Serialization
{
	public static class ParallelProcessingExtensions
	{
		/// <summary>
		/// Below this number of items, the overhead of processing in parallel outweighs its gains.
		/// </summary>
		public const int MinimumParallelItemCount = 64;

		/// <summary>
		/// Checks whether processing the given number of items in parallel is enabled and worthwhile.
		/// It is not when already processing within a parallel loop: starting parallel loops within parallel loops only adds overhead,
		/// as the outer loop already occupies the available workers.
		/// </summary>
		/// <param name="feature">The parallel processing feature, which may be null.</param>
		/// <param name="context">The context of the (de)serialization.</param>
		/// <param name="itemCount">The number of items to process.</param>
		/// <returns>True if the items should be processed in parallel.</returns>
		public static bool ShouldProcessInParallel(this IParallelProcessingFeature feature, in SerializationContext context, int itemCount)
		{
			return (feature != null) && feature.Enabled && (itemCount >= MinimumParallelItemCount) && !context.IsInParallelScope;
		}

		/// <summary>
		/// Processes each index in the range [0, itemCount). When enabled and worthwhile, the range is split into blocks that are processed in parallel.
		/// The body must only write results to a location of its own index, e.g. an array slot, so that no locking is needed and the order of the results is kept.
		/// When the body throws, the exception of the lowest failing index is rethrown unwrapped, the same one as when processing sequentially.
		/// </summary>
		/// <param name="feature">The parallel processing feature, which may be null.</param>
		/// <param name="context">The context of the (de)serialization.</param>
		/// <param name="itemCount">The number of items to process.</param>
		/// <param name="body">The work to perform for a single index, with the context to pass on to the serializer.</param>
		public static void ProcessIndices(this IParallelProcessingFeature feature, in SerializationContext context, int itemCount, Action<int, SerializationContext> body)
		{
			body.ThrowIfNull(nameof(body));

			if (feature.ShouldProcessInParallel(context, itemCount))
			{
				// The workers get a copy of the context, so that they continue from the nesting depth of the caller.
				// It is copied to a local, as a lambda can't capture an 'in' parameter.
				SerializationContext workerContext = context.ForParallelWorker();
				ParallelOptions parallelOptions = new ParallelOptions { CancellationToken = workerContext.CancellationToken };

				// A failure is kept together with its index, so that the failure of the lowest index is reported, as when processing sequentially.
				object failureLock = new object();
				int failedIndex = int.MaxValue;
				ExceptionDispatchInfo failure = null;

				// Each worker handles a block of indices, rather than invoking the body as a separate work item per index.
				// The blocks are ordered, so breaking the loop at a failing block still completes every block before it.
				Parallel.ForEach(Partitioner.Create(0, itemCount), parallelOptions, (range, loopState, blockIndex) =>
				{
					for (int index = range.Item1; index < range.Item2; index++)
					{
						// Blocks after a failing one don't need to finish, as their failures would not be reported.
						if (loopState.LowestBreakIteration.HasValue && (loopState.LowestBreakIteration.Value < blockIndex))
						{
							return;
						}

						try
						{
							body(index, workerContext);
						}
						catch (Exception e)
						{
							lock (failureLock)
							{
								if (index < failedIndex)
								{
									failedIndex = index;
									failure = ExceptionDispatchInfo.Capture(e);
								}
							}

							loopState.Break();
							return;
						}
					}
				});

				// Rethrown as is, rather than wrapped in an AggregateException, so that the same exception is thrown as when processing sequentially.
				failure?.Throw();
			}
			else
			{
				for (int index = 0; index < itemCount; index++)
				{
					body(index, context);
				}
			}
		}
	}
}
