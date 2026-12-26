using System;
using System.Collections.Concurrent;
using System.Linq;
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

				try
				{
					// Each worker handles a block of indices, rather than invoking the body as a separate work item per index.
					Parallel.ForEach(Partitioner.Create(0, itemCount), parallelOptions, range =>
					{
						for (int index = range.Item1; index < range.Item2; index++)
						{
							body(index, workerContext);
						}
					});
				}
				catch (AggregateException e) when (e.Flatten().InnerExceptions.All(inner => inner is OperationCanceledException))
				{
					// When the workers only stopped because of the cancellation, report it the same way as when processing sequentially.
					ExceptionDispatchInfo.Capture(e.Flatten().InnerExceptions[0]).Throw();
				}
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
