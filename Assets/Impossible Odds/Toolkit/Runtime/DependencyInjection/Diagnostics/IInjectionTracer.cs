using System.Reflection;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Receives every decision the dependency injector makes, to make injections traceable while debugging.
	/// Set an instance on <see cref="DependencyInjector.Tracer"/> to enable it.
	/// Note: injection can happen on several threads at once, so implementations should be thread-safe.
	/// </summary>
	public interface IInjectionTracer
	{
		/// <summary>
		/// Called before the members of an object are injected.
		/// </summary>
		/// <param name="target">The object being injected, or the type when its static members are injected.</param>
		/// <param name="container">The container used for the injection.</param>
		/// <param name="injectionId">The injection identifier, null or empty when none is used.</param>
		void OnInjectionStarted(object target, IReadOnlyDependencyContainer container, string injectionId);

		/// <summary>
		/// Called after all members of an object were processed. Always called after <see cref="OnInjectionStarted"/>,
		/// also when injecting a member throws an exception. Injections can nest, for example when a binding creates
		/// and injects a new instance while another object is being injected.
		/// </summary>
		void OnInjectionCompleted(object target, IReadOnlyDependencyContainer container, string injectionId);

		/// <summary>
		/// Called when a field or property got a value from the container.
		/// </summary>
		/// <param name="target">The object being injected, or the type when its static members are injected.</param>
		/// <param name="member">The field or property that was set.</param>
		/// <param name="value">The value that was assigned.</param>
		/// <param name="origin">Where the value came from.</param>
		void OnMemberInjected(object target, MemberInfo member, object value, BindingOrigin origin);

		/// <summary>
		/// Called when an injectable field, property or method was left untouched.
		/// </summary>
		/// <param name="target">The object being injected, or the type when its static members are injected.</param>
		/// <param name="member">The member that was skipped.</param>
		/// <param name="container">The container used for the injection.</param>
		/// <param name="reason">Why the member was skipped.</param>
		void OnMemberSkipped(object target, MemberInfo member, IReadOnlyDependencyContainer container, InjectionSkipReason reason);

		/// <summary>
		/// Called when a parameter of an injectable method or constructor got a value from the container.
		/// </summary>
		/// <param name="target">The object being injected, the type for static methods, or null for a constructor.</param>
		/// <param name="method">The method or constructor.</param>
		/// <param name="parameter">The parameter.</param>
		/// <param name="value">The value passed.</param>
		/// <param name="origin">Where the value came from.</param>
		void OnParameterInjected(object target, MethodBase method, ParameterInfo parameter, object value, BindingOrigin origin);

		/// <summary>
		/// Called when a parameter of an injectable method or constructor has no binding and gets its default value.
		/// </summary>
		/// <param name="target">The object being injected, the type for static methods, or null for a constructor.</param>
		/// <param name="method">The method or constructor.</param>
		/// <param name="parameter">The parameter.</param>
		/// <param name="container">The container used for the injection.</param>
		/// <param name="value">The default value passed.</param>
		void OnParameterDefaulted(object target, MethodBase method, ParameterInfo parameter, IReadOnlyDependencyContainer container, object value);
	}
}
