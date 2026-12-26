using System;
using System.Reflection;
using System.Threading;
using UnityEngine;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Writes injection decisions to the Unity console. Each message has the injected Unity object as its context,
	/// so clicking the message selects that object.
	/// Unity object names and hierarchy paths are only read on the thread that created the tracer,
	/// as Unity does not allow it on other threads. Elsewhere only type names are shown.
	/// </summary>
	public class LogInjectionTracer : IInjectionTracer
	{
		private const string Prefix = "[DI] ";

		private readonly int ownerThreadId;

		/// <summary>
		/// Log the fields, properties and parameters that got a value.
		/// </summary>
		public bool LogInjected { get; set; } = true;

		/// <summary>
		/// Log a warning for each injectable member without a binding in the container.
		/// </summary>
		public bool LogMissingBindings { get; set; } = true;

		/// <summary>
		/// Log members skipped because they are not marked for the injection identifier that is used.
		/// Off by default: this is usually intended, and can be very noisy.
		/// </summary>
		public bool LogInjectionIdMismatches { get; set; } = false;

		/// <summary>
		/// Log static members skipped because they were already injected earlier in the same run.
		/// </summary>
		public bool LogStaticMembersAlreadyInjected { get; set; } = false;

		/// <summary>
		/// Log the parameters that got a default value because there was no binding.
		/// A parameter without a declared default value is logged as a warning.
		/// </summary>
		public bool LogDefaultedParameters { get; set; } = true;

		/// <summary>
		/// Optional filter on the injected object (the type for static injection, or null for a constructor).
		/// Only injections for which it returns true are logged.
		/// </summary>
		public Func<object, bool> TargetFilter { get; set; } = null;

		public LogInjectionTracer()
		{
			ownerThreadId = Thread.CurrentThread.ManagedThreadId;
		}

		/// <inheritdoc />
		public virtual void OnInjectionStarted(object target, IReadOnlyDependencyContainer container, string injectionId)
		{
		}

		/// <inheritdoc />
		public virtual void OnInjectionCompleted(object target, IReadOnlyDependencyContainer container, string injectionId)
		{
		}

		/// <inheritdoc />
		public virtual void OnMemberInjected(object target, MemberInfo member, object value, BindingOrigin origin)
		{
			if (!LogInjected || !PassesFilter(target))
			{
				return;
			}

			Debug.Log($"{Prefix}{DescribeTarget(target)}.{member.Name} \u2190 {DescribeValue(value)} {DescribeOrigin(origin)}", GetContext(target));
		}

		/// <inheritdoc />
		public virtual void OnMemberSkipped(object target, MemberInfo member, IReadOnlyDependencyContainer container, InjectionSkipReason reason)
		{
			if (!PassesFilter(target))
			{
				return;
			}

			switch (reason)
			{
				case InjectionSkipReason.NoBinding:
					if (LogMissingBindings)
					{
						Debug.LogWarning($"{Prefix}{DescribeTarget(target)}.{member.Name} skipped: no binding for {GetMemberTypeName(member)} in '{GetContainerName(container)}'.", GetContext(target));
					}
					break;
				case InjectionSkipReason.InjectionIdMismatch:
					if (LogInjectionIdMismatches)
					{
						Debug.Log($"{Prefix}{DescribeTarget(target)}.{member.Name} skipped: not marked for the injection identifier in use.", GetContext(target));
					}
					break;
				case InjectionSkipReason.StaticMemberAlreadyInjected:
					if (LogStaticMembersAlreadyInjected)
					{
						Debug.Log($"{Prefix}{DescribeTarget(target)}.{member.Name} skipped: static member already injected through another type.", GetContext(target));
					}
					break;
			}
		}

		/// <inheritdoc />
		public virtual void OnParameterInjected(object target, MethodBase method, ParameterInfo parameter, object value, BindingOrigin origin)
		{
			if (!LogInjected || !PassesFilter(target))
			{
				return;
			}

			Debug.Log($"{Prefix}{DescribeMethod(target, method)}({parameter.Name}) \u2190 {DescribeValue(value)} {DescribeOrigin(origin)}", GetContext(target));
		}

		/// <inheritdoc />
		public virtual void OnParameterDefaulted(object target, MethodBase method, ParameterInfo parameter, IReadOnlyDependencyContainer container, object value)
		{
			if (!LogDefaultedParameters || !PassesFilter(target))
			{
				return;
			}

			string message = $"{Prefix}{DescribeMethod(target, method)}({parameter.Name}) got its default value {DescribeValue(value)}: no binding for {parameter.ParameterType.Name} in '{GetContainerName(container)}'.";
			if (parameter.HasDefaultValue)
			{
				Debug.Log(message, GetContext(target));
			}
			else
			{
				Debug.LogWarning(message, GetContext(target));
			}
		}

		protected bool PassesFilter(object target)
		{
			Func<object, bool> filter = TargetFilter;
			return (filter == null) || filter(target);
		}

		protected bool CanReadUnityObjects => Thread.CurrentThread.ManagedThreadId == ownerThreadId;

		protected UnityEngine.Object GetContext(object target)
		{
			return CanReadUnityObjects ? (target as UnityEngine.Object) : null;
		}

		protected string DescribeTarget(object target)
		{
			return InjectionTraceText.DescribeTarget(target, CanReadUnityObjects);
		}

		protected string DescribeMethod(object target, MethodBase method)
		{
			return InjectionTraceText.DescribeMethod(target, method, CanReadUnityObjects);
		}

		protected string DescribeValue(object value)
		{
			return InjectionTraceText.DescribeValue(value, CanReadUnityObjects);
		}

		protected string DescribeOrigin(BindingOrigin origin)
		{
			return $"from '{GetContainerName(origin.Container)}' ({origin.Source})";
		}

		protected static string GetContainerName(IReadOnlyDependencyContainer container)
		{
			return InjectionTraceText.GetContainerName(container);
		}

		private static string GetMemberTypeName(MemberInfo member)
		{
			Type memberType = InjectionTraceText.GetMemberType(member);
			return (memberType != null) ? memberType.Name : member.Name;
		}
	}
}
