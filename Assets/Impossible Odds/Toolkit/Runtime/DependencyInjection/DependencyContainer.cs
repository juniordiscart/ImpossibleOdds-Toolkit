using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace ImpossibleOdds.DependencyInjection
{
	public class DependencyContainer : IDependencyContainer
	{
		private readonly ConcurrentDictionary<Type, IDependencyBinding> bindings = new ConcurrentDictionary<Type, IDependencyBinding>();
		// Where each binding was registered. The binding is stored along with its source, so that a binding
		// that was replaced through the Bindings dictionary isn't reported with the source of the old one.
		private readonly ConcurrentDictionary<Type, (IDependencyBinding binding, BindingSource source)> sources = new ConcurrentDictionary<Type, (IDependencyBinding, BindingSource)>();

		/// <inheritdoc />
		public IDictionary<Type, IDependencyBinding> Bindings => bindings;

		/// <inheritdoc />
		public string Name { get; set; }

		public DependencyContainer()
		{
		}

		/// <param name="name">A name to tell this container apart while debugging.</param>
		public DependencyContainer(string name)
		{
			Name = name;
		}

		/// <inheritdoc />
		public IEnumerator<KeyValuePair<Type, IDependencyBinding>> GetEnumerator()
		{
			return bindings.GetEnumerator();
		}

		/// <inheritdoc />
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <inheritdoc />
		public void Register(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
		{
			binding.ThrowIfNull(nameof(binding));
			Register(binding.GetTypeBinding(), binding, callerFilePath, callerLineNumber);
		}

		/// <inheritdoc />
		public void Register<TTypeKey>(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
		{
			Register(typeof(TTypeKey), binding, callerFilePath, callerLineNumber);
		}

		/// <inheritdoc />
		public void Register(Type typeKey, IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
		{
			typeKey.ThrowIfNull(nameof(typeKey));
			binding.ThrowIfNull(nameof(binding));

			if (!typeKey.IsAssignableFrom(binding.GetTypeBinding()))
			{
				throw new DependencyInjectionException($"Type key {typeKey.Name} is not assignable from type {binding.GetTypeBinding().Name} as reported by {nameof(binding)}.");
			}

			bindings[typeKey] = binding;
			sources[typeKey] = (binding, new BindingSource(callerFilePath, callerLineNumber));
		}

		/// <inheritdoc />
		public void RegisterWithInterfaces(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
		{
			binding.ThrowIfNull(nameof(binding));
			RegisterWithInterfaces(binding.GetTypeBinding(), binding, callerFilePath, callerLineNumber);
		}

		/// <inheritdoc />
		public void RegisterWithInterfaces<T>(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
		{
			RegisterWithInterfaces(typeof(T), binding, callerFilePath, callerLineNumber);
		}

		/// <inheritdoc />
		public void RegisterWithInterfaces(Type typeKey, IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0)
		{
			typeKey.ThrowIfNull(nameof(typeKey));
			binding.ThrowIfNull(nameof(binding));

			IEnumerable<Type> bindingTypes = DependencyInjectionUtilities.GetTypeAndInterfaces(typeKey);
			foreach (Type t in bindingTypes)
			{
				Register(t, binding, callerFilePath, callerLineNumber);
			}
		}

		/// <inheritdoc />
		public bool BindingExists<TTypeKey>()
		{
			return BindingExists(typeof(TTypeKey));
		}

		/// <inheritdoc />
		public bool BindingExists(Type typeKey)
		{
			typeKey.ThrowIfNull(nameof(typeKey));
			return bindings.ContainsKey(typeKey);
		}

		/// <inheritdoc />
		public IDependencyBinding GetBinding<TTypeKey>()
		{
			return GetBinding(typeof(TTypeKey));
		}

		/// <inheritdoc />
		public IDependencyBinding GetBinding(Type typeKey)
		{
			typeKey.ThrowIfNull(nameof(typeKey));
			return bindings.TryGetValue(typeKey, out IDependencyBinding binding) ? binding : null;
		}

		/// <inheritdoc />
		public bool TryGetBindingOrigin(Type typeKey, out BindingOrigin origin)
		{
			typeKey.ThrowIfNull(nameof(typeKey));
			if (!bindings.TryGetValue(typeKey, out IDependencyBinding binding))
			{
				origin = default;
				return false;
			}

			BindingSource source = (sources.TryGetValue(typeKey, out var entry) && ReferenceEquals(entry.binding, binding)) ? entry.source : BindingSource.Unknown;
			origin = new BindingOrigin(this, binding, source);
			return true;
		}

		/// <inheritdoc />
		public bool Remove<TTypeKey>()
		{
			return Remove(typeof(TTypeKey));
		}

		/// <inheritdoc />
		public bool Remove(Type typeKey)
		{
			typeKey.ThrowIfNull(nameof(typeKey));
			sources.TryRemove(typeKey, out _);
			return bindings.TryRemove(typeKey, out _);
		}

		/// <summary>
		/// Get an instance of the requested type from a registered binding.
		/// </summary>
		/// <param name="typeOfObject">Type of object to look for in the resources container.</param>
		/// <returns>An instance of the requested type if a binding exists, null otherwise.</returns>
		public object GetInstance(Type typeOfObject)
		{
			return BindingExists(typeOfObject) ? GetBinding(typeOfObject).GetInstance() : null;
		}

		/// <summary>
		/// Get an instance of the requested type from a registered binding.
		/// </summary>
		/// <typeparam name="TTypeKey">Type of object to look for in the resources container.</typeparam>
		/// <returns>An instance of the requested type if a binding exists, null otherwise.</returns>
		public TTypeKey GetInstance<TTypeKey>()
		{
			return (TTypeKey)GetInstance(typeof(TTypeKey));
		}
	}
}