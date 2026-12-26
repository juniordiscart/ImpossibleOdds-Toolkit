using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("ScriptExecutionOrderTests")]

namespace ImpossibleOdds
{
	/// <summary>
	/// Assigns execution order values to scripts so that every script executes before the scripts it should execute before.
	/// Scripts with a fixed order keep it. Other scripts keep their current order value when it already satisfies their
	/// rules, and are otherwise moved by the smallest amount needed.
	/// </summary>
	internal static class ScriptExecutionOrderResolver
	{
		public static void Resolve(IEnumerable<ScriptExecutionInfo> scripts)
		{
			List<ScriptExecutionInfo> sorted = SortTopologically(CollectConstrained(scripts));
			Dictionary<ScriptExecutionInfo, UpperBound> upperBounds = ComputeUpperBounds(sorted);

			// Walk front to back: each script executes after the ones before it,
			// stays at or below its upper bound, and moves as little as possible.
			Dictionary<ScriptExecutionInfo, long> values = new Dictionary<ScriptExecutionInfo, long>(sorted.Count);
			foreach (ScriptExecutionInfo script in sorted)
			{
				long value;
				if (script.IsFixedOrder)
				{
					value = script.Order;
				}
				else
				{
					long lowerBound = long.MinValue;
					foreach (ScriptExecutionInfo before in script.ExecuteAfter)
					{
						lowerBound = System.Math.Max(lowerBound, values[before] + 1);
					}

					// The upper bound always leaves room above the scripts before this one, so this doesn't conflict.
					long upperBound = upperBounds.TryGetValue(script, out UpperBound bound) ? bound.Value : long.MaxValue;
					value = System.Math.Min(System.Math.Max(script.Order, lowerBound), upperBound);

					if ((value < int.MinValue) || (value > int.MaxValue))
					{
						throw new ImpossibleOddsException($"The execution order of {script.Type.Name} would have to be {value}, which is outside the range of valid execution order values.");
					}
				}

				values[script] = value;
			}

			foreach (ScriptExecutionInfo script in sorted)
			{
				if (!script.IsFixedOrder)
				{
					script.Order = (int)values[script];
				}
			}
		}

		/// <summary>
		/// All scripts that take part in an execution order rule, including the scripts the rules refer to.
		/// </summary>
		private static List<ScriptExecutionInfo> CollectConstrained(IEnumerable<ScriptExecutionInfo> scripts)
		{
			HashSet<ScriptExecutionInfo> seen = new HashSet<ScriptExecutionInfo>();
			List<ScriptExecutionInfo> result = new List<ScriptExecutionInfo>();
			Stack<ScriptExecutionInfo> pending = new Stack<ScriptExecutionInfo>();

			foreach (ScriptExecutionInfo script in scripts)
			{
				if (!script.HasDependencies)
				{
					continue;
				}

				pending.Push(script);
				while (pending.Count > 0)
				{
					ScriptExecutionInfo current = pending.Pop();
					if (!seen.Add(current))
					{
						continue;
					}

					result.Add(current);
					foreach (ScriptExecutionInfo other in current.ExecuteBefore.Concat(current.ExecuteAfter))
					{
						pending.Push(other);
					}
				}
			}

			return result;
		}

		/// <summary>
		/// Orders the scripts so that every script comes before the scripts it should execute before.
		/// </summary>
		private static List<ScriptExecutionInfo> SortTopologically(List<ScriptExecutionInfo> scripts)
		{
			Dictionary<ScriptExecutionInfo, int> remainingBefore = scripts.ToDictionary(s => s, s => s.ExecuteAfter.Count);
			Queue<ScriptExecutionInfo> ready = new Queue<ScriptExecutionInfo>(scripts.Where(s => remainingBefore[s] == 0));
			List<ScriptExecutionInfo> sorted = new List<ScriptExecutionInfo>(scripts.Count);

			while (ready.Count > 0)
			{
				ScriptExecutionInfo script = ready.Dequeue();
				sorted.Add(script);
				foreach (ScriptExecutionInfo after in script.ExecuteBefore)
				{
					if (--remainingBefore[after] == 0)
					{
						ready.Enqueue(after);
					}
				}
			}

			if (sorted.Count < scripts.Count)
			{
				HashSet<ScriptExecutionInfo> unsorted = new HashSet<ScriptExecutionInfo>(scripts.Where(s => remainingBefore[s] > 0));
				throw new ImpossibleOddsException($"Cyclic script execution order dependencies detected: {string.Join(" -> ", FindCycle(unsorted).Select(s => s.Type.Name))}.");
			}

			return sorted;
		}

		/// <summary>
		/// Finds a cycle among the scripts that could not be sorted. Each of them has at least one
		/// unsorted script that should execute before it, so walking back along those always ends in a cycle.
		/// </summary>
		private static List<ScriptExecutionInfo> FindCycle(HashSet<ScriptExecutionInfo> unsorted)
		{
			List<ScriptExecutionInfo> path = new List<ScriptExecutionInfo>();
			Dictionary<ScriptExecutionInfo, int> pathIndex = new Dictionary<ScriptExecutionInfo, int>();

			ScriptExecutionInfo current = unsorted.First();
			while (!pathIndex.ContainsKey(current))
			{
				pathIndex[current] = path.Count;
				path.Add(current);
				current = current.ExecuteAfter.First(unsorted.Contains);
			}

			// The path was walked backwards: reverse it so that it reads in execution order.
			List<ScriptExecutionInfo> cycle = path.GetRange(pathIndex[current], path.Count - pathIndex[current]);
			cycle.Add(current);
			cycle.Reverse();
			return cycle;
		}

		/// <summary>
		/// For each script that has to execute before a fixed order script, the highest order value it can take.
		/// Throws when a fixed order script can't stay at its value.
		/// </summary>
		private static Dictionary<ScriptExecutionInfo, UpperBound> ComputeUpperBounds(List<ScriptExecutionInfo> sorted)
		{
			Dictionary<ScriptExecutionInfo, UpperBound> bounds = new Dictionary<ScriptExecutionInfo, UpperBound>();
			for (int i = sorted.Count - 1; i >= 0; --i)
			{
				ScriptExecutionInfo script = sorted[i];
				UpperBound tightest = null;
				foreach (ScriptExecutionInfo after in script.ExecuteBefore)
				{
					if (bounds.TryGetValue(after, out UpperBound afterBound) && ((tightest == null) || ((afterBound.Value - 1) < tightest.Value)))
					{
						tightest = new UpperBound(afterBound.Value - 1, after, afterBound.Source);
					}
				}

				if (script.IsFixedOrder)
				{
					if ((tightest != null) && (tightest.Value < script.Order))
					{
						throw CreateConflictException(script, tightest, bounds);
					}

					bounds[script] = new UpperBound(script.Order, null, script);
				}
				else if (tightest != null)
				{
					bounds[script] = tightest;
				}
			}

			return bounds;
		}

		private static ImpossibleOddsException CreateConflictException(ScriptExecutionInfo script, UpperBound bound, Dictionary<ScriptExecutionInfo, UpperBound> bounds)
		{
			List<string> chain = new List<string>() { script.Type.Name };
			for (ScriptExecutionInfo next = bound.Next; next != null; next = bounds[next].Next)
			{
				chain.Add(next.Type.Name);
			}

			return new ImpossibleOddsException(
				$"{script.Type.Name} has a fixed execution order of {script.Order}, but has to execute before {bound.Source.Type.Name}, " +
				$"which has a fixed execution order of {bound.Source.Order}. This leaves no valid execution order values for: {string.Join(" -> ", chain)}.");
		}

		private sealed class UpperBound
		{
			/// <summary>
			/// The highest execution order value the script can take.
			/// </summary>
			public long Value { get; }

			/// <summary>
			/// The next script on the way to the source, or null if this is the source itself.
			/// </summary>
			public ScriptExecutionInfo Next { get; }

			/// <summary>
			/// The fixed order script that imposes this bound.
			/// </summary>
			public ScriptExecutionInfo Source { get; }

			public UpperBound(long value, ScriptExecutionInfo next, ScriptExecutionInfo source)
			{
				Value = value;
				Next = next;
				Source = source;
			}
		}
	}
}
