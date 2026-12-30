using System;
using System.Reflection;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine.Events;

namespace ImpossibleOdds
{
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: caches of type information, which only changes with a domain reload.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class DelegateExtensions
	{
		private static readonly ConcurrentDictionary<Type, FieldInfo[]> InstanceDelegateFieldCache = new ConcurrentDictionary<Type, FieldInfo[]>();
		private static readonly ConcurrentDictionary<Type, FieldInfo[]> StaticDelegateFieldCache = new ConcurrentDictionary<Type, FieldInfo[]>();

		/// <summary>
		/// Removes the handlers of the target from the delegates and field-like events found on the source.
		/// <list type="bullet">
		/// <item><description>Instance source: the instance delegate fields declared anywhere in the source's type hierarchy are purged. Static fields are left untouched.</description></item>
		/// <item><description>Static source (pass a <see cref="Type"/>): only the static delegate fields declared on that exact type are purged, not those of its base types. Static members are not inherited: a subscription through a derived type ends up on the base type's field.</description></item>
		/// <item><description>Instance target: a handler is removed when it is an instance method bound to the target, regardless of which class in the target's hierarchy declares it.</description></item>
		/// <item><description>Static target (pass a <see cref="Type"/>): a handler is removed when it is a static method declared on that exact type.</description></item>
		/// </list>
		/// Only methods written by hand are considered. Compiler-generated methods, i.e. lambdas, anonymous methods and local functions, are never removed,
		/// whatever they capture: keep a reference to such a delegate and unsubscribe it yourself.
		/// Read-only delegate fields are skipped, as nothing can subscribe to them after construction.
		/// This method is not thread-safe with regards to subscriptions made on the source concurrently.
		/// </summary>
		/// <param name="source">The object, or the type in case of static delegates, of which the delegates will be purged.</param>
		/// <param name="target">The object, or the type in case of static methods, of which the handlers will be removed.</param>
		/// <exception cref="ArgumentNullException">Thrown when the source or target is null.</exception>
		/// <exception cref="ArgumentException">Thrown when the source is a type that still has open generic parameters.</exception>
		public static void PurgeDelegatesOf(this object source, object target)
		{
			source.ThrowIfNull(nameof(source));
			target.ThrowIfNull(nameof(target));

			bool isStaticSource = source is Type;
			Type sourceType = isStaticSource ? (Type)source : source.GetType();
			object sourceInstance = isStaticSource ? null : source;

			if (isStaticSource && sourceType.ContainsGenericParameters)
			{
				throw new ArgumentException(
					$"The static delegates of type {sourceType.Name} cannot be purged as it has open generic parameters.", nameof(source));
			}

			FieldInfo[] fields = isStaticSource ? GetStaticDelegateFields(sourceType) : GetInstanceDelegateFields(sourceType);
			foreach (FieldInfo field in fields)
			{
				if (!(field.GetValue(sourceInstance) is Delegate current))
				{
					continue;
				}

				Delegate[] invocationList = current.GetInvocationList();
				List<Delegate> keep = null;
				for (int i = 0; i < invocationList.Length; ++i)
				{
					if (IsHandlerOf(invocationList[i], target))
					{
						if (keep == null)
						{
							keep = new List<Delegate>(invocationList.Length);
							for (int j = 0; j < i; ++j)
							{
								keep.Add(invocationList[j]);
							}
						}
					}
					else if (keep != null)
					{
						keep.Add(invocationList[i]);
					}
				}

				// Only write back when something was removed.
				if (keep != null)
				{
					field.SetValue(sourceInstance, Delegate.Combine(keep.ToArray()));
				}
			}
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull(this Action del)
		{
			del?.Invoke();
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1>(this Action<T1> del, T1 p1)
		{
			del?.Invoke(p1);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2>(this Action<T1, T2> del, T1 p1, T2 p2)
		{
			del?.Invoke(p1, p2);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2, T3>(this Action<T1, T2, T3> del, T1 p1, T2 p2, T3 p3)
		{
			del?.Invoke(p1, p2, p3);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2, T3, T4>(this Action<T1, T2, T3, T4> del, T1 p1, T2 p2, T3 p3, T4 p4)
		{
			del?.Invoke(p1, p2, p3, p4);
		}

		/// <summary>
		/// Invokes the function if not null and returns the result. If the function is null, then the default value for type of TResult is returned.
		/// </summary>
		public static TResult InvokeIfNotNull<TResult>(this Func<TResult> func)
		{
			return (func != null) ? func() : default(TResult);
		}

		/// <summary>
		/// Invokes the function if not null and returns the result. If the function is null, then the default value for type of TResult is returned.
		/// </summary>
		public static TResult InvokeIfNotNull<T1, TResult>(this Func<T1, TResult> func, T1 p1)
		{
			return (func != null) ? func(p1) : default(TResult);
		}

		/// <summary>
		/// Invokes the function if not null and returns the result. If the function is null, then the default value for type of TResult is returned.
		/// </summary>
		public static TResult InvokeIfNotNull<T1, T2, TResult>(this Func<T1, T2, TResult> func, T1 p1, T2 p2)
		{
			return (func != null) ? func(p1, p2) : default(TResult);
		}

		/// <summary>
		/// Invokes the function if not null and returns the result. If the function is null, then the default value for type of TResult is returned.
		/// </summary>
		public static TResult InvokeIfNotNull<T1, T2, T3, TResult>(this Func<T1, T2, T3, TResult> func, T1 p1, T2 p2, T3 p3)
		{
			return (func != null) ? func(p1, p2, p3) : default(TResult);
		}

		/// <summary>
		/// Invokes the function if not null and returns the result. If the function is null, then the default value for type of TResult is returned.
		/// </summary>
		public static TResult InvokeIfNotNull<T1, T2, T3, T4, TResult>(this Func<T1, T2, T3, T4, TResult> func, T1 p1, T2 p2, T3 p3, T4 p4)
		{
			return (func != null) ? func(p1, p2, p3, p4) : default(TResult);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull(this UnityAction del)
		{
			del?.Invoke();
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1>(this UnityAction<T1> del, T1 p1)
		{
			del?.Invoke(p1);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2>(this UnityAction<T1, T2> del, T1 p1, T2 p2)
		{
			del?.Invoke(p1, p2);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2, T3>(this UnityAction<T1, T2, T3> del, T1 p1, T2 p2, T3 p3)
		{
			del?.Invoke(p1, p2, p3);
		}

		/// <summary>
		/// Invokes the action if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2, T3, T4>(this UnityAction<T1, T2, T3, T4> del, T1 p1, T2 p2, T3 p3, T4 p4)
		{
			del?.Invoke(p1, p2, p3, p4);
		}

		/// <summary>
		/// Invokes the event if it is not null.
		/// </summary>
		public static void InvokeIfNotNull(this UnityEvent del)
		{
			del?.Invoke();
		}

		/// <summary>
		/// Invokes the event if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1>(this UnityEvent<T1> del, T1 p1)
		{
			del?.Invoke(p1);
		}

		/// <summary>
		/// Invokes the event if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2>(this UnityEvent<T1, T2> del, T1 p1, T2 p2)
		{
			del?.Invoke(p1, p2);
		}

		/// <summary>
		/// Invokes the event if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2, T3>(this UnityEvent<T1, T2, T3> del, T1 p1, T2 p2, T3 p3)
		{
			del?.Invoke(p1, p2, p3);
		}

		/// <summary>
		/// Invokes the event if it is not null.
		/// </summary>
		public static void InvokeIfNotNull<T1, T2, T3, T4>(this UnityEvent<T1, T2, T3, T4> del, T1 p1, T2 p2, T3 p3, T4 p4)
		{
			del?.Invoke(p1, p2, p3, p4);
		}

		private static bool IsHandlerOf(Delegate handler, object target)
		{
			MethodInfo method = handler.Method;
			if (IsCompilerGenerated(method))
			{
				return false;
			}

			if (target is Type targetType)
			{
				return method.IsStatic && (method.DeclaringType == targetType);
			}
			else
			{
				return !method.IsStatic && ReferenceEquals(handler.Target, target);
			}
		}

		/// <summary>
		/// Lambdas, anonymous methods and local functions get names, or are placed in types,
		/// that contain a '&lt;' character, which is not allowed in C# identifiers.
		/// </summary>
		private static bool IsCompilerGenerated(MethodInfo method)
		{
			if (method.Name.IndexOf('<') >= 0)
			{
				return true;
			}

			for (Type type = method.DeclaringType; type != null; type = type.DeclaringType)
			{
				if ((type.Name.IndexOf('<') >= 0) || type.IsDefined(typeof(CompilerGeneratedAttribute), false))
				{
					return true;
				}
			}

			return false;
		}

		private static FieldInfo[] GetInstanceDelegateFields(Type type)
		{
			if (InstanceDelegateFieldCache.TryGetValue(type, out FieldInfo[] cached))
			{
				return cached;
			}

			const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
			List<FieldInfo> fields = new List<FieldInfo>();
			for (Type typeIt = type; (typeIt != null) && (typeIt != typeof(object)); typeIt = typeIt.BaseType)
			{
				AddDelegateFields(typeIt.GetFields(flags), fields);
			}

			return InstanceDelegateFieldCache.GetOrAdd(type, fields.ToArray());
		}

		private static FieldInfo[] GetStaticDelegateFields(Type type)
		{
			if (StaticDelegateFieldCache.TryGetValue(type, out FieldInfo[] cached))
			{
				return cached;
			}

			const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
			List<FieldInfo> fields = new List<FieldInfo>();
			AddDelegateFields(type.GetFields(flags), fields);
			return StaticDelegateFieldCache.GetOrAdd(type, fields.ToArray());
		}

		private static void AddDelegateFields(FieldInfo[] candidates, List<FieldInfo> result)
		{
			foreach (FieldInfo field in candidates)
			{
				if (!field.IsInitOnly && !field.IsLiteral && typeof(Delegate).IsAssignableFrom(field.FieldType))
				{
					result.Add(field);
				}
			}
		}
	}
}