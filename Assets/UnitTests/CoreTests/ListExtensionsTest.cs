using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds;
using NUnit.Framework;

namespace Tests
{
	public class ListExtensionsTest
	{
		[TestCase(new int[0], 3, new[] { 3 })]
		[TestCase(new[] { -1, 0, 5, 66 }, -5, new[] { -5, -1, 0, 5, 66 })]
		[TestCase(new[] { -1, 0, 5, 66 }, 9, new[] { -1, 0, 5, 9, 66 })] // The example from the documentation.
		[TestCase(new[] { -1, 0, 5, 66 }, 100, new[] { -1, 0, 5, 66, 100 })]
		[TestCase(new[] { -1, 0, 5, 66 }, 5, new[] { -1, 0, 5, 5, 66 })]
		[TestCase(new[] { 1, 2, 3, 4, 5, 6, 7 }, 0, new[] { 0, 1, 2, 3, 4, 5, 6, 7 })]
		[TestCase(new[] { 1, 2, 3, 4, 5, 6, 7 }, 8, new[] { 1, 2, 3, 4, 5, 6, 7, 8 })]
		public void SortedInsert_Value_KeepsTheListSorted(int[] initial, int value, int[] expected)
		{
			List<int> list = new List<int>(initial);

			list.SortedInsert(value);

			CollectionAssert.AreEqual(expected, list);
		}

		[Test]
		public void SortedInsert_UnsortedValues_EachIsInsertedInPlace()
		{
			List<int> list = new List<int>() { 1, 5, 9 };

			list.SortedInsert(new[] { 7, 0, 10, 5 });

			CollectionAssert.AreEqual(new[] { 0, 1, 5, 5, 7, 9, 10 }, list);
		}

		[Test]
		public void SortedInsert_CustomComparison_FollowsTheComparison()
		{
			// Sorted by length, longest first.
			List<string> names = new List<string>() { "Alice", "Bob", "Al" };
			Comparison<string> longestFirst = (a, b) => b.Length.CompareTo(a.Length);

			names.SortedInsert("Dave", longestFirst);
			names.SortedInsert(new[] { "A", "Carol" }, longestFirst);

			CollectionAssert.AreEqual(new[] { 5, 5, 4, 3, 2, 1 }, names.Select(n => n.Length));
			Assert.AreEqual("Dave", names[2]);
		}

		[Test]
		public void SortedInsert_NonGenericList_KeepsTheListSorted()
		{
			IList list = new ArrayList() { 1, 5, 9 };

			list.SortedInsert(7);
			list.SortedInsert(new IComparable[] { 10, 0 });

			CollectionAssert.AreEqual(new[] { 0, 1, 5, 7, 9, 10 }, list);
		}

		[Test]
		public void SortedInsert_NullArguments_ThrowArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => ((List<int>)null).SortedInsert(1));
			Assert.Throws<ArgumentNullException>(() => new List<int>().SortedInsert(1, (Comparison<int>)null));
			Assert.Throws<ArgumentNullException>(() => new List<int>().SortedInsert((IEnumerable<int>)null));
		}

		[TestCase(false)]
		[TestCase(true)]
		public void Shuffle_KeepsTheElementsAndReachesEveryOrder(bool useUnityRandom)
		{
			System.Random random = new System.Random(1234);
			UnityEngine.Random.State unityRandomState = UnityEngine.Random.state;
			UnityEngine.Random.InitState(1234);

			HashSet<string> orders = new HashSet<string>();
			try
			{
				for (int i = 0; i < 600; ++i)
				{
					List<int> list = new List<int>() { 1, 2, 3 };
					if (useUnityRandom)
					{
						list.Shuffle();
					}
					else
					{
						list.Shuffle(random);
					}

					CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, list);
					orders.Add(string.Join(",", list));
				}
			}
			finally
			{
				UnityEngine.Random.state = unityRandomState;
			}

			// All 3! orders: a biased shuffle (e.g. never leaving an element in place) misses some of them.
			Assert.AreEqual(6, orders.Count);
		}

		[Test]
		public void Shuffle_SameSeed_GivesTheSameOrder()
		{
			List<int> first = Enumerable.Range(0, 20).ToList();
			List<int> second = Enumerable.Range(0, 20).ToList();

			first.Shuffle(new System.Random(42));
			second.Shuffle(new System.Random(42));

			CollectionAssert.AreEqual(first, second);
		}

		[Test]
		public void Swap_SwapsTheElements()
		{
			string[] values = { "a", "b", "c" };

			values.Swap(0, 2);

			CollectionAssert.AreEqual(new[] { "c", "b", "a" }, values);
		}

		[TestCase(-1, 0, "i")]
		[TestCase(3, 0, "i")]
		[TestCase(0, -1, "j")]
		[TestCase(0, 3, "j")]
		public void Swap_IndexOutOfRange_ThrowsAndLeavesTheListUntouched(int i, int j, string paramName)
		{
			List<string> values = new List<string>() { "a", "b", "c" };

			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => values.Swap(i, j));
			Assert.AreEqual(paramName, exception.ParamName);
			CollectionAssert.AreEqual(new[] { "a", "b", "c" }, values);
		}

		[TestCase("b", true, 1)]
		[TestCase(null, true, 0)]
		[TestCase("x", false, -1)]
		public void TryFindIndex_ArrayWithNullEntries_FindsTheMatch(string match, bool found, int expectedIndex)
		{
			string[] values = { null, "b", null };

			Assert.AreEqual(found, values.TryFindIndex(match, out int index));
			Assert.AreEqual(expectedIndex, index);
		}
	}
}
