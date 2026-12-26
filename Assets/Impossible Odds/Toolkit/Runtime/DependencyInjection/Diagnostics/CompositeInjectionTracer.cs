using System.Collections.Generic;
using System.Reflection;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Passes every injection event on to several tracers, e.g. a <see cref="LogInjectionTracer"/> and a <see cref="RecordingInjectionTracer"/>.
	/// </summary>
	public class CompositeInjectionTracer : IInjectionTracer
	{
		private readonly IInjectionTracer[] tracers;

		public CompositeInjectionTracer(params IInjectionTracer[] tracers)
		{
			tracers.ThrowIfNull(nameof(tracers));
			this.tracers = (IInjectionTracer[])tracers.Clone();
		}

		/// <summary>
		/// The tracers the events are passed on to, in order.
		/// </summary>
		public IReadOnlyList<IInjectionTracer> Tracers => tracers;

		/// <inheritdoc />
		public void OnInjectionStarted(object target, IReadOnlyDependencyContainer container, string injectionId)
		{
			foreach (IInjectionTracer tracer in tracers)
			{
				tracer?.OnInjectionStarted(target, container, injectionId);
			}
		}

		/// <inheritdoc />
		public void OnInjectionCompleted(object target, IReadOnlyDependencyContainer container, string injectionId)
		{
			foreach (IInjectionTracer tracer in tracers)
			{
				tracer?.OnInjectionCompleted(target, container, injectionId);
			}
		}

		/// <inheritdoc />
		public void OnMemberInjected(object target, MemberInfo member, object value, BindingOrigin origin)
		{
			foreach (IInjectionTracer tracer in tracers)
			{
				tracer?.OnMemberInjected(target, member, value, origin);
			}
		}

		/// <inheritdoc />
		public void OnMemberSkipped(object target, MemberInfo member, IReadOnlyDependencyContainer container, InjectionSkipReason reason)
		{
			foreach (IInjectionTracer tracer in tracers)
			{
				tracer?.OnMemberSkipped(target, member, container, reason);
			}
		}

		/// <inheritdoc />
		public void OnParameterInjected(object target, MethodBase method, ParameterInfo parameter, object value, BindingOrigin origin)
		{
			foreach (IInjectionTracer tracer in tracers)
			{
				tracer?.OnParameterInjected(target, method, parameter, value, origin);
			}
		}

		/// <inheritdoc />
		public void OnParameterDefaulted(object target, MethodBase method, ParameterInfo parameter, IReadOnlyDependencyContainer container, object value)
		{
			foreach (IInjectionTracer tracer in tracers)
			{
				tracer?.OnParameterDefaulted(target, method, parameter, container, value);
			}
		}
	}
}
