using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace ImpossibleOdds.Runnables
{
	public class Runner : MonoBehaviour, IRunner, IFixedRunner, ILateRunner, IRoutineRunner
	{
		private readonly RunnableCollection<IRunnable> runnables = new RunnableCollection<IRunnable>();
		private readonly RunnableCollection<IFixedRunnable> fixedRunnables = new RunnableCollection<IFixedRunnable>();
		private readonly RunnableCollection<ILateRunnable> lateRunnables = new RunnableCollection<ILateRunnable>();

		/// <summary>
		/// The number of runnables registered for Update. A runnable removed during an update isn't counted anymore.
		/// </summary>
		public int UpdateCount => runnables.Count;

		/// <summary>
		/// The number of runnables registered for FixedUpdate. A runnable removed during an update isn't counted anymore.
		/// </summary>
		public int FixedUpdateCount => fixedRunnables.Count;

		/// <summary>
		/// The number of runnables registered for LateUpdate. A runnable removed during an update isn't counted anymore.
		/// </summary>
		public int LateUpdateCount => lateRunnables.Count;

		/// <inheritdoc />
		public void AddUpdate(IRunnable runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));
			ThrowIfDestroyed();

			if (!runnables.Add(runnable))
			{
				return;
			}

			Log.Info(this, $"Added runnable of type {runnable.GetType().Name} to {GetType().Name}.");
		}

		/// <inheritdoc />
		public void AddFixedUpdate(IFixedRunnable runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));
			ThrowIfDestroyed();

			if (!fixedRunnables.Add(runnable))
			{
				return;
			}

			Log.Info(this, $"Added fixed runnable of type {runnable.GetType().Name} to {GetType().Name}.");
		}

		/// <inheritdoc />
		public void AddLateUpdate(ILateRunnable runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));
			ThrowIfDestroyed();

			if (!lateRunnables.Add(runnable))
			{
				return;
			}

			Log.Info(this, $"Added late runnable of type {runnable.GetType().Name} to {GetType().Name}.");
		}

		/// <summary>
		/// Adds an object to every kind of update, depending on the object's implemented interfaces.
		/// </summary>
		/// <param name="runnable">The object to hook into every type of update.</param>
		public void AddForAllUpdates(object runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));

			if (runnable is IRunnable regularUpdate)
			{
				AddUpdate(regularUpdate);
			}

			if (runnable is IFixedRunnable fixedUpdate)
			{
				AddFixedUpdate(fixedUpdate);
			}

			if (runnable is ILateRunnable lateUpdate)
			{
				AddLateUpdate(lateUpdate);
			}
		}

		/// <inheritdoc />
		public void RemoveUpdate(IRunnable runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));

			if (runnables.Remove(runnable))
			{
				Log.Info(this, $"Removed runnable of type {runnable.GetType().Name} from {GetType().Name}.");
			}
		}

		/// <inheritdoc />
		public void RemoveFixedUpdate(IFixedRunnable runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));

			if (fixedRunnables.Remove(runnable))
			{
				Log.Info(this, $"Removed fixed runnable of type {runnable.GetType().Name} from {GetType().Name}.");
			}
		}

		/// <inheritdoc />
		public void RemoveLateUpdate(ILateRunnable runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));

			if (lateRunnables.Remove(runnable))
			{
				Log.Info(this, $"Removed late runnable of type {runnable.GetType().Name} from {GetType().Name}.");
			}
		}

		/// <summary>
		/// Removes the object from every kind of update, depending on the object's implemented interfaces.
		/// </summary>
		/// <param name="runnable">The object to unhook from every type of update.</param>
		public void RemoveFromAllUpdates(object runnable)
		{
			runnable.ThrowIfNull(nameof(runnable));

			if (runnable is IRunnable regularUpdate)
			{
				RemoveUpdate(regularUpdate);
			}

			if (runnable is IFixedRunnable fixedUpdate)
			{
				RemoveFixedUpdate(fixedUpdate);
			}

			if (runnable is ILateRunnable lateUpdate)
			{
				RemoveLateUpdate(lateUpdate);
			}
		}

		/// <inheritdoc />
		public new Coroutine StartCoroutine(IEnumerator routineHandle)
		{
			routineHandle.ThrowIfNull(nameof(routineHandle));
			return base.StartCoroutine(routineHandle);
		}

		/// <inheritdoc />
		public new void StopCoroutine(IEnumerator routineHandle)
		{
			routineHandle.ThrowIfNull(nameof(routineHandle));
			base.StopCoroutine(routineHandle);
		}

		/// <inheritdoc />
		public new void StopCoroutine(Coroutine routineHandle)
		{
			routineHandle.ThrowIfNull(nameof(routineHandle));
			base.StopCoroutine(routineHandle);
		}

		/// <summary>
		/// Runnables added to a destroyed runner would never be updated.
		/// Removing is still allowed, so that runnables can unregister during shutdown without checks.
		/// </summary>
		private void ThrowIfDestroyed()
		{
			if (this == null)
			{
				throw new RunnablesException($"Cannot add a runnable to a {GetType().Name} that has been destroyed.");
			}
		}

		protected virtual void Update()
		{
			runnables.Invoke(this, r => r.Update());
		}

		protected virtual void FixedUpdate()
		{
			fixedRunnables.Invoke(this, r => r.FixedUpdate());
		}

		protected virtual void LateUpdate()
		{
			lateRunnables.Invoke(this, r => r.LateUpdate());
		}

		/// <summary>
		/// Holds the runnables of one kind of update. Runnables can be added and removed while the collection is
		/// being invoked: a removed runnable isn't called anymore, an added one is called from the next invocation on.
		/// </summary>
#if UNITY_6000_5_OR_NEWER
		// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
		[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
		private sealed class RunnableCollection<T>
		where T : class
		{
			private static readonly Predicate<T> IsRemoved = r => r == null;

			private readonly List<T> items = new List<T>();
			private int invocationDepth = 0;
			private bool hasRemovedItems = false;
			private int count = 0;

			/// <summary>
			/// The number of registered items, without the slots of items removed during an invocation.
			/// </summary>
			public int Count => count;

			public bool Add(T item)
			{
				if (items.Contains(item))
				{
					return false;
				}

				items.Add(item);
				count++;
				return true;
			}

			public bool Remove(T item)
			{
				int index = items.IndexOf(item);
				if (index < 0)
				{
					return false;
				}

				if (invocationDepth > 0)
				{
					// Keep the indices of the running loop intact. The slot is cleared once the loop is done.
					items[index] = null;
					hasRemovedItems = true;
				}
				else
				{
					items.RemoveAt(index);
				}

				count--;
				return true;
			}

			/// <summary>
			/// Calls the action on every runnable. An exception thrown by one runnable is logged,
			/// and doesn't keep the others from being called.
			/// </summary>
			public void Invoke(UnityEngine.Object context, Action<T> action)
			{
				invocationDepth++;
				try
				{
					// Runnables added during the loop are past this count, and are called from the next invocation on.
					int count = items.Count;
					for (int i = 0; i < count; ++i)
					{
						T item = items[i];
						if (item == null)
						{
							continue;
						}

						try
						{
							action(item);
						}
						catch (Exception e)
						{
							Log.Exception(context, e);
						}
					}
				}
				finally
				{
					invocationDepth--;
					if ((invocationDepth == 0) && hasRemovedItems)
					{
						items.RemoveAll(IsRemoved);
						hasRemovedItems = false;
					}
				}
			}
		}
	}
}