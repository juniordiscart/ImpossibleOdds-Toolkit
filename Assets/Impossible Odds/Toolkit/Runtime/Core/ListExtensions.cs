/// <summary>
/// Sorted list extensions found on: https://www.jacksondunstan.com/articles/3189
/// </summary>
using System;
using System.Collections;
using System.Collections.Generic;

namespace ImpossibleOdds
{

	/// <summary>
	/// List extensions.
	/// </summary>
	public static class ListExtensions
	{
		/// <summary>
		/// Shuffles a list's elements using Unity's random number generator.
		/// Source: https://stackoverflow.com/a/1262619
		/// </summary>
		/// <param name="list">The list whose elements should be shuffled.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void Shuffle<T>(this IList<T> list)
		{
			list.ThrowIfNull(nameof(list));

			int n = list.Count;
			while (n > 1)
			{
				n--;
				int k = UnityEngine.Random.Range(0, n + 1);
				list.Swap(n, k);
			}
		}

		/// <summary>
		/// Shuffles a list's elements with the provided random number generator.
		/// Source: https://stackoverflow.com/a/1262619
		/// </summary>
		/// <param name="list">The list whose elements should be shuffled.</param>
		/// <param name="rnd">The random number generator.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void Shuffle<T>(this IList<T> list, Random rnd)
		{
			list.ThrowIfNull(nameof(list));
			rnd.ThrowIfNull(nameof(rnd));

			int n = list.Count;
			while (n > 1)
			{
				n--;
				int k = rnd.Next(0, n + 1);
				list.Swap(n, k);
			}
		}

		/// <summary>
		/// Swaps two elements in place.
		/// Source: https://stackoverflow.com/a/22668974/892910
		/// </summary>
		/// <param name="list">The list in which to swap the elements.</param>
		/// <param name="i">The index of the first element to swap.</param>
		/// <param name="j">The index of the second element to swap.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void Swap<T>(this IList<T> list, int i, int j)
		{
			list.ThrowIfNull(nameof(list));

			if ((i < 0) || (i >= list.Count))
			{
				throw new ArgumentOutOfRangeException(nameof(i), i, $"The index is outside of the list, which has size {list.Count}.");
			}
			else if ((j < 0) || (j >= list.Count))
			{
				throw new ArgumentOutOfRangeException(nameof(j), j, $"The index is outside of the list, which has size {list.Count}.");
			}

			(list[i], list[j]) = (list[j], list[i]);
		}

		/// <summary>
		/// Inserts a value in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the element.</param>
		/// <param name="value">Value to insert.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void SortedInsert<T>(this IList<T> list, T value)
		where T : IComparable<T>
		{
			SortedInsert(list, value, (a, b) => a.CompareTo(b));
		}

		/// <summary>
		/// Inserts a collection of values in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the elements.</param>
		/// <param name="values">The elements to be added to the list.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void SortedInsert<T>(this IList<T> list, IEnumerable<T> values)
		where T : IComparable<T>
		{
			values.ThrowIfNull(nameof(values));
			foreach (T value in values)
			{
				list.SortedInsert(value);
			}
		}

		/// <summary>
		/// Inserts a value in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the value.</param>
		/// <param name="value">Value to insert.</param>
		/// <param name="comparison">Comparison operator to determine the order of elements.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void SortedInsert<T>(this IList<T> list, T value, Comparison<T> comparison)
		{
			list.ThrowIfNull(nameof(list));
			comparison.ThrowIfNull(nameof(comparison));

			// If no elements exist in the list, add it.
			if (list.Count == 0)
			{
				list.Add(value);
				return;
			}

			// Search for the insertion index using binary search.
			int startIndex = 0;
			int endIndex = list.Count;
			while (endIndex > startIndex)
			{
				int windowSize = endIndex - startIndex;
				int middleIndex = startIndex + (windowSize / 2);
				T middleValue = list[middleIndex];
				int compareToResult = comparison(middleValue, value);
				if (compareToResult == 0)
				{
					list.Insert(middleIndex, value);
					return;
				}
				else if (compareToResult < 0)
				{
					startIndex = middleIndex + 1;
				}
				else
				{
					endIndex = middleIndex;
				}
			}

			list.Insert(startIndex, value);
		}

		/// <summary>
		/// Inserts a set of values in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the values.</param>
		/// <param name="values">Values to insert.</param>
		/// <param name="comparison">Comparison operator to determine the order of elements.</param>
		/// <typeparam name="T">The element type of the list.</typeparam>
		public static void SortedInsert<T>(this IList<T> list, IEnumerable<T> values, Comparison<T> comparison)
		{
			values.ThrowIfNull(nameof(values));
			comparison.ThrowIfNull(nameof(comparison));

			foreach (T value in values)
			{
				list.SortedInsert(value, comparison);
			}
		}

		/// <summary>
		/// Inserts a value in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the value.</param>
		/// <param name="value">Value to insert.</param>
		public static void SortedInsert(this IList list, IComparable value)
		{
			SortedInsert(list, value, (a, b) => a.CompareTo(b));
		}

		/// <summary>
		/// Inserts a set of values in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the values.</param>
		/// <param name="values">Values to insert.</param>
		public static void SortedInsert(this IList list, IEnumerable<IComparable> values)
		{
			values.ThrowIfNull(nameof(values));
			foreach (IComparable value in values)
			{
				list.SortedInsert(value);
			}
		}

		/// <summary>
		/// Inserts a value in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the values.</param>
		/// <param name="value">Value to insert.</param>
		/// <param name="comparison">Comparison operator to determine the order of elements.</param>
		public static void SortedInsert(this IList list, IComparable value, Comparison<IComparable> comparison)
		{
			comparison.ThrowIfNull(nameof(comparison));

			// If no elements exist in the list, add it.
			if (list.Count == 0)
			{
				list.Add(value);
				return;
			}

			int startIndex = 0;
			int endIndex = list.Count;
			while (endIndex > startIndex)
			{
				int windowSize = endIndex - startIndex;
				int middleIndex = startIndex + (windowSize / 2);
				IComparable middleValue = (IComparable)list[middleIndex];
				int compareToResult = comparison(middleValue, value);
				if (compareToResult == 0)
				{
					list.Insert(middleIndex, value);
					return;
				}
				else if (compareToResult < 0)
				{
					startIndex = middleIndex + 1;
				}
				else
				{
					endIndex = middleIndex;
				}
			}

			list.Insert(startIndex, value);
		}

		/// <summary>
		/// Inserts a set of values in the list, assuming it is already sorted, preserving the order of elements.
		/// </summary>
		/// <param name="list">The list in which to insert the values.</param>
		/// <param name="values">Values to insert.</param>
		/// <param name="comparison">Comparison operator to determine the order of elements.</param>
		public static void SortedInsert(this IList list, IEnumerable<IComparable> values, Comparison<IComparable> comparison)
		{
			values.ThrowIfNull(nameof(values));
			comparison.ThrowIfNull(nameof(comparison));

			foreach (IComparable value in values)
			{
				list.SortedInsert(value, comparison);
			}
		}

		/// <summary>
		/// Tries to find the index of the element that matches.
		/// </summary>
		/// <returns>True if an element is present that matches, false otherwise.</returns>
		public static bool TryFindIndex<TElement>(this TElement[] arr, Predicate<TElement> match, out int index)
		{
			arr.ThrowIfNull(nameof(arr));
			index = Array.FindIndex(arr, match);
			return index >= 0;
		}

		/// <summary>
		/// Tries to find the index of the element that matches.
		/// </summary>
		/// <returns>True if an element is present that matches, false otherwise.</returns>
		public static bool TryFindIndex<TElement>(this TElement[] arr, TElement match, out int index)
		{
			arr.ThrowIfNull(nameof(arr));
			EqualityComparer<TElement> comparer = EqualityComparer<TElement>.Default;
			for (int i = 0; i < arr.Length; ++i)
			{
				// The default comparer handles null entries, and doesn't box value types.
				if (!comparer.Equals(arr[i], match))
				{
					continue;
				}

				index = i;
				return true;
			}

			index = -1;
			return false;
		}

		/// <summary>
		/// Tries to find the index of the element that matches the query.
		/// </summary>
		/// <returns>True if an element is present that matches, false otherwise.</returns>
		public static bool TryFindIndex<TElement>(this IReadOnlyList<TElement> l, Predicate<TElement> query, out int index)
		{
			l.ThrowIfNull(nameof(l));
			query.ThrowIfNull(nameof(query));

			for (int i = 0; i < l.Count; ++i)
			{
				if (!query(l[i]))
				{
					continue;
				}

				index = i;
				return true;
			}

			index = -1;
			return false;
		}

		/// <summary>
		/// Tries to find the index of the element that matches.
		/// </summary>
		/// <returns>True if an element is present that matches, false otherwise.</returns>
		public static bool TryFindIndex<TElement>(this IReadOnlyList<TElement> l, TElement match, out int index)
		{
			bool isValueType = typeof(TElement).IsValueType;

			l.ThrowIfNull(nameof(l));
			for (int i = 0; i < l.Count; ++i)
			{
				if ((!isValueType || !l[i].Equals(match)) && (isValueType || !Equals(l[i], match)))
				{
					continue;
				}

				index = i;
				return true;
			}

			index = -1;
			return false;
		}

		/// <summary>
		/// Tries to find the index of the element that matches.
		/// </summary>
		/// <returns>True if an element is present that matches, false otherwise.</returns>
		public static bool TryFindIndex(this Array l, object match, out int index)
		{
			l.ThrowIfNull(nameof(l));
			for (int i = 0; i < l.Length; i++)
			{
				if (Equals(l.GetValue(i), match))
				{
					index = i;
					return true;
				}
			}

			index = -1;
			return false;
		}
		
		/// <summary>
		/// Tries to find the item that matches search query.
		/// </summary>
		/// <returns>True if an element is present that matches, false otherwise.</returns>
		public static bool TryFind<TElement>(this IReadOnlyList<TElement> l, Predicate<TElement> query, out TElement result)
		{
			l.ThrowIfNull(nameof(l));
			query.ThrowIfNull(nameof(query));

			for (int i = 0; i < l.Count; ++i)
			{
				if (!query(l[i]))
				{
					continue;
				}

				result = l[i];
				return true;
			}

			result = default;
			return false;
		}
		
		/// <summary>
		/// Checks whether the collection is null or empty.
		/// </summary>
		/// <param name="c">The collection to test.</param>
		/// <returns>True if the collection is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty(this ICollection c)
		{
			return (c == null) || (c.Count == 0);
		}

		/// <summary>
		/// Checks whether the collection is null or empty.
		/// </summary>
		/// <param name="c">The collection to test.</param>
		/// <returns>True if the collection is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this ICollection<TElement> c)
		{
			return (c == null) || (c.Count == 0);
		}

		/// <summary>
		/// Checks whether the collection is null or empty.
		/// </summary>
		/// <param name="c">The collection to test.</param>
		/// <returns>True if the collection is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this IReadOnlyCollection<TElement> c)
		{
			return (c == null) || (c.Count == 0);
		}

		/// <summary>
		/// Checks whether the array is null or empty.
		/// </summary>
		/// <param name="c">The array to test.</param>
		/// <returns>True if the array is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this TElement[] c)
		{
			return (c == null) || (c.Length == 0);
		}

		/// <summary>
		/// Checks whether the list is null or empty.
		/// </summary>
		/// <param name="c">The list to test.</param>
		/// <returns>True if the list is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this List<TElement> c)
		{
			return (c == null) || (c.Count == 0);
		}

		/// <summary>
		/// Checks whether the hash set is null or empty.
		/// </summary>
		/// <param name="c">The hash set to test.</param>
		/// <returns>True if the hash set is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this HashSet<TElement> c)
		{
			return (c == null) || (c.Count == 0);
		}

		/// <summary>
		/// Checks whether the dictionary is null or empty.
		/// </summary>
		/// <param name="d">The dictionary to test.</param>
		/// <returns>True if the dictionary is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TKey, TValue>(this Dictionary<TKey, TValue> d)
		{
			return (d == null) || (d.Count == 0);
		}

		/// <summary>
		/// Checks whether the queue is null or empty.
		/// </summary>
		/// <param name="q">The queue to test.</param>
		/// <returns>True if the queue is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this Queue<TElement> q)
		{
			return (q == null) || (q.Count == 0);
		}

		/// <summary>
		/// Checks whether the stack is null or empty.
		/// </summary>
		/// <param name="s">The stack to test.</param>
		/// <returns>True if the stack is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty<TElement>(this Stack<TElement> s)
		{
			return (s == null) || (s.Count == 0);
		}

		/// <summary>
		/// Checks whether the collection is null or empty.
		/// </summary>
		/// <param name="a">The collection to test.</param>
		/// <returns>True if the collection is either null, or has 0 elements in it. False otherwise.</returns>
		public static bool IsNullOrEmpty(this ArrayList a)
		{
			return (a == null) || (a.Count == 0);
		}
	}
}