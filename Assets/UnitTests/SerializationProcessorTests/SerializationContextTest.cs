using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	public class SerializationContextTest
	{
		[JsonObject]
		public class Node
		{
			[JsonField]
			public Node Next;
		}

		[Test]
		public void ConstructorValidatesArguments()
		{
			Assert.Throws<ArgumentNullException>(() => new SerializationContext(null));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SerializationContext(new JsonSerializationDefinition(), default, 0));

			SerializationContext context = new SerializationContext(new JsonSerializationDefinition());
			Assert.IsTrue(context.IsValid);
			Assert.AreEqual(0, context.Depth);
			Assert.AreEqual(SerializationContext.DefaultMaxDepth, context.MaxDepth);
			Assert.IsFalse(context.IsInParallelScope);
		}

		[Test]
		public void EnterIncreasesDepthUpToTheMaximum()
		{
			SerializationContext context = new SerializationContext(new JsonSerializationDefinition(), default, 2);
			SerializationContext nested = context.Enter().Enter();

			Assert.AreEqual(0, context.Depth, "The context is passed by value, so entering a level doesn't change the original.");
			Assert.AreEqual(2, nested.Depth);
			Assert.Throws<SerializationException>(() => nested.Enter());
		}

		[Test]
		public void EnterThrowsWhenCancelled()
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			SerializationContext context = new SerializationContext(new JsonSerializationDefinition(), source.Token);
			Assert.DoesNotThrow(() => context.Enter());

			source.Cancel();
			Assert.Throws<OperationCanceledException>(() => context.Enter());
		}

		[Test]
		public void DerivedContextsKeepTheirState()
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			JsonSerializationDefinition other = new JsonSerializationDefinition();
			SerializationContext nested = new SerializationContext(new JsonSerializationDefinition(), source.Token, 10).Enter();

			SerializationContext worker = nested.ForParallelWorker();
			Assert.IsTrue(worker.IsInParallelScope);
			Assert.AreEqual(nested.Depth, worker.Depth);

			SerializationContext switched = worker.WithDefinition(other);
			Assert.AreSame(other, switched.Definition);
			Assert.AreEqual(nested.Depth, switched.Depth);
			Assert.AreEqual(10, switched.MaxDepth);
			Assert.AreEqual(source.Token, switched.CancellationToken);
			Assert.IsTrue(switched.IsInParallelScope);
			Assert.Throws<ArgumentNullException>(() => worker.WithDefinition(null));
		}

		[Test]
		public void SerializerRejectsDefaultContext()
		{
			Assert.Throws<ArgumentException>(() => Serializer.Serialize(1, default(SerializationContext)));
			Assert.Throws<ArgumentException>(() => Serializer.Deserialize(typeof(int), 1, default(SerializationContext)));
			Assert.Throws<ArgumentException>(() => Serializer.Deserialize(new List<object>(), new List<object>(), default(SerializationContext)));
		}

		[Test]
		public void SerializerUsesTheDepthOfTheContext()
		{
			// The lists and the value are at depths 1 to 4. This also checks that the processors pass the context on to their nested calls.
			List<object> data = new List<object> { new List<object> { new List<object> { 1 } } };
			JsonSerializationDefinition definition = new JsonSerializationDefinition();

			Assert.Throws<SerializationException>(() => Serializer.Serialize(data, new SerializationContext(definition, default, 3)));
			Assert.DoesNotThrow(() => Serializer.Serialize(data, new SerializationContext(definition, default, 4)));

			Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(List<List<List<int>>>), data, new SerializationContext(definition, default, 3)));
			Assert.DoesNotThrow(() => Serializer.Deserialize(typeof(List<List<List<int>>>), data, new SerializationContext(definition, default, 4)));
		}

		[Test]
		public void ObjectGraphWithACycleThrowsRatherThanOverflowingTheStack()
		{
			Node node = new Node();
			node.Next = node;

			SerializationException exception = Assert.Throws<SerializationException>(() => Serializer.Serialize(node, new SerializationContext(new JsonSerializationDefinition())));
			StringAssert.Contains(SerializationContext.DefaultMaxDepth.ToString(), exception.Message, "The error names the maximum depth.");
		}

		[Test]
		public void SerializerStopsWhenTheContextIsCancelled()
		{
			using CancellationTokenSource source = new CancellationTokenSource();
			source.Cancel();
			SerializationContext context = new SerializationContext(new JsonSerializationDefinition(), source.Token);

			Assert.Throws<OperationCanceledException>(() => Serializer.Serialize(new List<object> { 1 }, context));
			Assert.Throws<OperationCanceledException>(() => Serializer.Deserialize(typeof(List<int>), new List<object> { 1 }, context));
		}

		[Test]
		public void ParallelWorkersContinueFromTheDepthOfTheCaller()
		{
			// Enough elements to be processed in parallel. The outer list, inner lists and values are at depths 1 to 3.
			List<object> data = Enumerable.Range(0, ParallelProcessingExtensions.MinimumParallelItemCount * 2)
				.Select(i => (object)new List<object> { i })
				.ToList();
			JsonSerializationDefinition definition = new JsonSerializationDefinition(true);

			Assert.Throws<SerializationException>(() => Serializer.Serialize(data, new SerializationContext(definition, default, 2)));
			Assert.DoesNotThrow(() => Serializer.Serialize(data, new SerializationContext(definition, default, 3)));
		}
	}
}
