using System;
using System.Runtime.CompilerServices;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Dependency container interface.
	/// </summary>
	public interface IDependencyContainer : IReadOnlyDependencyContainer
	{
		/// <summary>
		/// Remove the binding for the given type.
		/// </summary>
		/// <typeparam name="T">The type for which to remove the binding.</typeparam>
		/// <returns>True, when the binding got removed successfully.</returns>
		bool Remove<T>();
		/// <summary>
		/// Remove the binding for the given type.
		/// </summary>
		/// <param name="typeKey">The type for which to remove the binding.</param>
		/// <returns>True, when the binding got removed successfully.</returns>
		bool Remove(Type typeKey);

		/// <summary>
		/// Register the type reported by the binding to the binding itself.
		/// </summary>
		/// <param name="binding">The binding to bind.</param>
		/// <param name="callerFilePath">Filled in by the compiler: the file that registers the binding, kept for diagnostics.</param>
		/// <param name="callerLineNumber">Filled in by the compiler: the line that registers the binding, kept for diagnostics.</param>
		void Register(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0);
		/// <summary>
		/// Register the binding to the given type. The binding's reported type should be assignable to the given type.
		/// </summary>
		/// <param name="binding">The binding to bind.</param>
		/// <typeparam name="T">The type to which the binding is to be bound.</typeparam>
		/// <param name="callerFilePath">Filled in by the compiler: the file that registers the binding, kept for diagnostics.</param>
		/// <param name="callerLineNumber">Filled in by the compiler: the line that registers the binding, kept for diagnostics.</param>
		void Register<T>(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0);
		/// <summary>
		/// Register the binding to the given type. The binding's reported type should be assignable to the given type.
		/// </summary>
		/// <param name="typeKey">The type to which the binding is to be bound.</param>
		/// <param name="binding">The binding to bind.</param>
		/// <param name="callerFilePath">Filled in by the compiler: the file that registers the binding, kept for diagnostics.</param>
		/// <param name="callerLineNumber">Filled in by the compiler: the line that registers the binding, kept for diagnostics.</param>
		void Register(Type typeKey, IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0);

		/// <summary>
		/// Register the binding to its reported type and all of its implemented interfaces.
		/// </summary>
		/// <param name="binding">The binding to register.</param>
		/// <param name="callerFilePath">Filled in by the compiler: the file that registers the binding, kept for diagnostics.</param>
		/// <param name="callerLineNumber">Filled in by the compiler: the line that registers the binding, kept for diagnostics.</param>
		void RegisterWithInterfaces(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0);
		/// <summary>
		/// Register the binding to the type and its implemented interfaces. The binding's reported type should be assignable to the given type.
		/// </summary>
		/// <param name="binding">The binding to register.</param>
		/// <typeparam name="TTypeKey">The type key to which the binding is to be registered.</typeparam>
		/// <param name="callerFilePath">Filled in by the compiler: the file that registers the binding, kept for diagnostics.</param>
		/// <param name="callerLineNumber">Filled in by the compiler: the line that registers the binding, kept for diagnostics.</param>
		void RegisterWithInterfaces<TTypeKey>(IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0);
		/// <summary>
		/// Register the binding to the type and its implemented interfaces. The binding's reported type should be assignable to the given type.
		/// </summary>
		/// <param name="typeKey">The type key to which the binding is to be registered.</param>
		/// <param name="binding">The binding to register.</param>
		/// <param name="callerFilePath">Filled in by the compiler: the file that registers the binding, kept for diagnostics.</param>
		/// <param name="callerLineNumber">Filled in by the compiler: the line that registers the binding, kept for diagnostics.</param>
		void RegisterWithInterfaces(Type typeKey, IDependencyBinding binding, [CallerFilePath] string callerFilePath = "", [CallerLineNumber] int callerLineNumber = 0);
	}
}