using System;
using System.Threading;

namespace ImpossibleOdds.Serialization
{
	/// <summary>
	/// The state of a single (de)serialization call: the definition that guides it, its cancellation token and how deep it is nested.
	/// The context is passed by value, so each nesting level holds its own copy, also on the worker threads of parallel processing.
	/// </summary>
	public readonly struct SerializationContext
	{
		/// <summary>
		/// The default maximum nesting depth of the values that are (de)serialized.
		/// </summary>
		public const int DefaultMaxDepth = 256;

		/// <summary>
		/// The serialization definition that guides the (de)serialization.
		/// </summary>
		public ISerializationDefinition Definition { get; }

		/// <summary>
		/// The token that stops the (de)serialization at the next value when cancelled.
		/// </summary>
		public CancellationToken CancellationToken { get; }

		/// <summary>
		/// The nesting depth of the value being processed. The value passed in by the caller is at depth 1.
		/// </summary>
		public int Depth { get; }

		/// <summary>
		/// The maximum nesting depth. Deeper data, or an object graph with a cycle, throws a SerializationException,
		/// rather than overflowing the stack, which can't be caught and stops the application.
		/// </summary>
		public int MaxDepth { get; }

		/// <summary>
		/// True when processing within a parallel loop, so that nested collections and objects don't start another one.
		/// </summary>
		public bool IsInParallelScope { get; }

		/// <summary>
		/// True if the context was created with a definition, rather than being a default value.
		/// </summary>
		public bool IsValid => Definition != null;

		/// <summary>
		/// Create the context for a new (de)serialization call.
		/// </summary>
		/// <param name="definition">The serialization definition that guides the (de)serialization.</param>
		/// <param name="cancellationToken">The token that stops the (de)serialization at the next value when cancelled.</param>
		/// <param name="maxDepth">The maximum nesting depth of the values that are (de)serialized.</param>
		/// <exception cref="ArgumentOutOfRangeException">The maximum depth is less than 1.</exception>
		public SerializationContext(ISerializationDefinition definition, CancellationToken cancellationToken = default, int maxDepth = DefaultMaxDepth)
			: this(definition, cancellationToken, 0, maxDepth, false)
		{
			definition.ThrowIfNull(nameof(definition));

			if (maxDepth < 1)
			{
				throw new ArgumentOutOfRangeException(nameof(maxDepth), $"{nameof(MaxDepth)} is expected to be at least 1.");
			}
		}

		private SerializationContext(ISerializationDefinition definition, CancellationToken cancellationToken, int depth, int maxDepth, bool isInParallelScope)
		{
			Definition = definition;
			CancellationToken = cancellationToken;
			Depth = depth;
			MaxDepth = maxDepth;
			IsInParallelScope = isInParallelScope;
		}

		/// <summary>
		/// The context one nesting level deeper.
		/// </summary>
		/// <exception cref="OperationCanceledException">The (de)serialization has been cancelled.</exception>
		/// <exception cref="SerializationException">The new level is deeper than the maximum depth.</exception>
		public SerializationContext Enter()
		{
			CancellationToken.ThrowIfCancellationRequested();

			if (Depth >= MaxDepth)
			{
				throw new SerializationException($"The data is nested deeper than the maximum depth of {MaxDepth}. The object graph may contain a cycle.");
			}

			return new SerializationContext(Definition, CancellationToken, Depth + 1, MaxDepth, IsInParallelScope);
		}

		/// <summary>
		/// The same context, for the work done by a worker of a parallel loop.
		/// </summary>
		public SerializationContext ForParallelWorker()
		{
			return new SerializationContext(Definition, CancellationToken, Depth, MaxDepth, true);
		}

		/// <summary>
		/// The same context with a different definition, for processors that hand part of the data to another definition.
		/// </summary>
		/// <param name="definition">The serialization definition that guides the (de)serialization from here on.</param>
		public SerializationContext WithDefinition(ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));
			return new SerializationContext(definition, CancellationToken, Depth, MaxDepth, IsInParallelScope);
		}
	}
}
