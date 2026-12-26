using System;
using System.Collections.Generic;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Read-only access to check on and get bindings in a dependency resources container.
	/// </summary>
	public interface IReadOnlyDependencyContainer : IEnumerable<KeyValuePair<Type, IDependencyBinding>>
	{
		/// <summary>
		/// A name to tell this container apart while debugging, such as the scope it belongs to. May be null or empty.
		/// </summary>
		string Name { get; }

		/// <summary>
		/// Finds where the binding for the given type comes from: the container that holds it, and where it was registered.
		/// Intended for diagnostics, not for resolving dependencies.
		/// </summary>
		/// <param name="typeKey">The type for which to find the binding's origin.</param>
		/// <param name="origin">The origin of the binding, if it exists.</param>
		/// <returns>True if a binding exists for the type.</returns>
		bool TryGetBindingOrigin(Type typeKey, out BindingOrigin origin);

		/// <summary>
		/// Checks whether a binding exists for the given type.
		/// </summary>
		/// <typeparam name="TTypeKey">The type to check the binding for.</typeparam>
		/// <returns>True if the binding exists.</returns>
		bool BindingExists<TTypeKey>();

		/// <summary>
		/// Checks whether a binding exists for the given type.
		/// </summary>
		/// <param name="typeKey">The type to check the binding for.</param>
		/// <returns>True if the binding exists.</returns>
		bool BindingExists(Type typeKey);

		/// <summary>
		/// Retrieves the binding for type the given type.
		/// </summary>
		/// <typeparam name="TTypeKey">The type for which to get the binding.</typeparam>
		/// <returns>The binding, if it exists.</returns>
		IDependencyBinding GetBinding<TTypeKey>();

		/// <summary>
		/// Retrieves the binding for the given type.
		/// </summary>
		/// <param name="typeKey">The type for which to get the binding.</param>
		/// <returns>The binding, if it exists.</returns>
		IDependencyBinding GetBinding(Type typeKey);
	}
}