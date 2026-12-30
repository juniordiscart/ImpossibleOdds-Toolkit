using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Reuses instances of a prefab instead of creating and destroying them all the time.
	/// A new instance is injected from the pool's container right after it's created, so pooled objects
	/// get their dependencies like everything else in the scene. See Docs/DependencyInjection.md#extension-methods.
	/// </summary>
	public class ComponentPool<T>
		where T : Component
	{
		private readonly T prefab;
		private readonly Transform parent;
		private readonly IReadOnlyDependencyContainer container;
		private readonly Stack<T> available = new Stack<T>();
		private readonly List<T> all = new List<T>();

		/// <summary>
		/// Number of instances in use.
		/// </summary>
		public int ActiveCount
		{
			get => all.Count - available.Count;
		}

		public ComponentPool(T prefab, Transform parent, IReadOnlyDependencyContainer container)
		{
			prefab.ThrowIfNull(nameof(prefab));
			container.ThrowIfNull(nameof(container));

			this.prefab = prefab;
			this.parent = parent;
			this.container = container;
		}

		public T Get(Vector3 position, Quaternion rotation)
		{
			T instance;
			if (available.Count > 0)
			{
				instance = available.Pop();
				instance.transform.SetPositionAndRotation(position, rotation);
			}
			else
			{
				instance = Object.Instantiate(prefab, position, rotation, parent);
				instance.gameObject.Inject(container, true);
				all.Add(instance);
			}

			instance.gameObject.SetActive(true);
			return instance;
		}

		public void Release(T instance)
		{
			if ((instance == null) || !instance.gameObject.activeSelf)
			{
				return;
			}

			instance.gameObject.SetActive(false);
			available.Push(instance);
		}

		/// <summary>
		/// Destroys every instance the pool created.
		/// </summary>
		public void Clear()
		{
			foreach (T instance in all)
			{
				if (instance != null)
				{
					Object.Destroy(instance.gameObject);
				}
			}

			all.Clear();
			available.Clear();
		}
	}
}
