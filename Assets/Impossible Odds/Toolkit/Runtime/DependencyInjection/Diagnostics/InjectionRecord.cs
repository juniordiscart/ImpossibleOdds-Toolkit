using System;
using System.Reflection;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// One injection event, as kept by the <see cref="RecordingInjectionTracer"/>.
	/// The injected object and value are only referenced weakly, and the container only by name,
	/// so that the records don't keep objects alive after they are destroyed or unloaded.
	/// </summary>
	public sealed class InjectionRecord
	{
		private WeakReference target = null;
		private WeakReference value = null;

		/// <summary>
		/// The order in which the record was made, starting at 1.
		/// </summary>
		public long Sequence { get; internal set; }

		/// <summary>
		/// The injection this record belongs to: the sequence of its <see cref="InjectionRecordKind.InjectionStarted"/> record,
		/// or 0 when it doesn't belong to one, as with constructor parameters of a top-level CreateAndInject call.
		/// For an InjectionStarted record, this is its own sequence.
		/// </summary>
		public long GroupId { get; internal set; }

		/// <summary>
		/// For an InjectionStarted record: the injection that was going on when this one started, or 0 when none.
		/// </summary>
		public long ParentGroupId { get; internal set; }

		public InjectionRecordKind Kind { get; internal set; }

		/// <summary>
		/// When the record was made.
		/// </summary>
		public DateTime TimeUtc { get; internal set; }

		/// <summary>
		/// The frame in which the record was made, or -1 when it was made on another thread than the one that created the recorder.
		/// </summary>
		public int Frame { get; internal set; }

		/// <summary>
		/// The managed thread on which the injection took place.
		/// </summary>
		public int ThreadId { get; internal set; }

		/// <summary>
		/// The type of the injected object, the type whose static members were injected, or the type being constructed.
		/// </summary>
		public Type TargetType { get; internal set; }

		/// <summary>
		/// True when the static members of <see cref="TargetType"/> were injected.
		/// </summary>
		public bool IsStaticInjection { get; internal set; }

		/// <summary>
		/// A description of the injected object, including its hierarchy path for components injected on the main thread.
		/// </summary>
		public string TargetLabel { get; internal set; }

		/// <summary>
		/// The injected object, if it is still alive. Null for static injection and constructor parameters.
		/// </summary>
		public object Target => target?.Target;

		/// <summary>
		/// The injection identifier used, null or empty when none was used.
		/// </summary>
		public string InjectionId { get; internal set; }

		/// <summary>
		/// The field, property or method for member records, the method or constructor for parameter records.
		/// </summary>
		public MemberInfo Member { get; internal set; }

		/// <summary>
		/// The parameter, for parameter records.
		/// </summary>
		public ParameterInfo Parameter { get; internal set; }

		/// <summary>
		/// A short description of the member or parameter, e.g. "health" or "Init(service)".
		/// </summary>
		public string MemberLabel { get; internal set; }

		/// <summary>
		/// The type that needed a binding: the type of the field, property or parameter. Null for methods.
		/// </summary>
		public Type RequiredType { get; internal set; }

		/// <summary>
		/// A description of the injected value.
		/// </summary>
		public string ValueLabel { get; internal set; }

		/// <summary>
		/// The injected value, if it is a Unity object that is still alive. Other values are only described by <see cref="ValueLabel"/>.
		/// </summary>
		public UnityEngine.Object UnityValue => value?.Target as UnityEngine.Object;

		/// <summary>
		/// The name of the container that supplied the value or was searched for it.
		/// For a composite container that supplied a value, this is the child container that holds the binding.
		/// </summary>
		public string ContainerName { get; internal set; }

		/// <summary>
		/// The type of the binding that supplied the value.
		/// </summary>
		public Type BindingType { get; internal set; }

		/// <summary>
		/// Where the binding that supplied the value was registered.
		/// </summary>
		public BindingSource Source { get; internal set; }

		/// <summary>
		/// Why the member was skipped, for <see cref="InjectionRecordKind.MemberSkipped"/> records.
		/// </summary>
		public InjectionSkipReason SkipReason { get; internal set; }

		/// <summary>
		/// For <see cref="InjectionRecordKind.ParameterDefaulted"/> records: true when the parameter declares a default value,
		/// which makes the missing binding likely intended.
		/// </summary>
		public bool ParameterHasDefaultValue { get; internal set; }

		/// <summary>
		/// True for records that usually point at a mistake: a member without a binding,
		/// or a parameter without a binding nor a declared default value.
		/// </summary>
		public bool IsProblem
		{
			get
			{
				return ((Kind == InjectionRecordKind.MemberSkipped) && (SkipReason == InjectionSkipReason.NoBinding)) ||
					((Kind == InjectionRecordKind.ParameterDefaulted) && !ParameterHasDefaultValue);
			}
		}

		internal void SetTarget(object targetObject)
		{
			target = ((targetObject != null) && !(targetObject is Type)) ? new WeakReference(targetObject) : null;
		}

		internal void SetValue(object valueObject)
		{
			value = (valueObject is UnityEngine.Object) ? new WeakReference(valueObject) : null;
		}
	}
}
