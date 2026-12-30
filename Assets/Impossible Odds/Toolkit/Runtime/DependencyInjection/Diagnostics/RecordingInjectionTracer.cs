using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using UnityEngine;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Keeps the most recent injection events in memory, for an editor window, a test or your own diagnostics.
	/// Records are grouped per injected object: each injection starts with an <see cref="InjectionRecordKind.InjectionStarted"/>
	/// record, and the records of its members carry its sequence as their group id. Injections that start while another one
	/// is going on, such as an instance created by a binding, refer to the outer injection as their parent.
	/// When the buffer is full, the oldest records are dropped.
	/// This tracer is thread-safe. Unity object names and hierarchy paths are only read on the thread that created it.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: a per-thread stack that's empty again after every injection.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public class RecordingInjectionTracer : IInjectionTracer
	{
		public const int DefaultCapacity = 10000;

		// The injections going on per thread, innermost on top. The tracer is stored along so that several recorders can be active at once.
		[ThreadStatic]
		private static Stack<(RecordingInjectionTracer tracer, long groupId, object target)> openInjections;

		private readonly object bufferLock = new object();
		private readonly InjectionRecord[] buffer;
		private readonly int ownerThreadId;
		private int first = 0;
		private int count = 0;
		private long lastSequence = 0;
		private int version = 0;

		public RecordingInjectionTracer()
		: this(DefaultCapacity)
		{
		}

		/// <param name="capacity">The maximum number of records kept.</param>
		public RecordingInjectionTracer(int capacity)
		{
			if (capacity <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity), "The capacity must be larger than 0.");
			}

			buffer = new InjectionRecord[capacity];
			ownerThreadId = Thread.CurrentThread.ManagedThreadId;
		}

		/// <summary>
		/// The maximum number of records kept.
		/// </summary>
		public int Capacity => buffer.Length;

		/// <summary>
		/// The number of records currently kept.
		/// </summary>
		public int Count
		{
			get
			{
				lock (bufferLock)
				{
					return count;
				}
			}
		}

		/// <summary>
		/// Changes whenever a record is added or the records are cleared, to tell cheaply whether there is anything new.
		/// </summary>
		public int Version => Volatile.Read(ref version);

		/// <summary>
		/// Record members skipped because they are not marked for the injection identifier in use.
		/// Off by default: this is usually intended, and can fill the buffer quickly.
		/// </summary>
		public bool RecordInjectionIdMismatches { get; set; } = false;

		/// <summary>
		/// Optional filter on the injected object (the type for static injection, or null for a constructor).
		/// Only injections for which it returns true are recorded.
		/// </summary>
		public Func<object, bool> TargetFilter { get; set; } = null;

		/// <summary>
		/// A copy of the records, oldest first.
		/// </summary>
		public InjectionRecord[] GetRecords()
		{
			lock (bufferLock)
			{
				InjectionRecord[] records = new InjectionRecord[count];
				for (int i = 0; i < count; ++i)
				{
					records[i] = buffer[(first + i) % buffer.Length];
				}

				return records;
			}
		}

		/// <summary>
		/// The records about the given object, oldest first: the start of each of its injections and the records of its members.
		/// </summary>
		/// <param name="target">The injected object.</param>
		public List<InjectionRecord> GetRecordsFor(object target)
		{
			target.ThrowIfNull(nameof(target));

			List<InjectionRecord> result = new List<InjectionRecord>();
			foreach (InjectionRecord record in GetRecords())
			{
				if (ReferenceEquals(record.Target, target))
				{
					result.Add(record);
				}
			}

			return result;
		}

		/// <summary>
		/// Removes all records.
		/// </summary>
		public void Clear()
		{
			lock (bufferLock)
			{
				Array.Clear(buffer, 0, buffer.Length);
				first = 0;
				count = 0;
				++version;
			}
		}

		/// <inheritdoc />
		public void OnInjectionStarted(object target, IReadOnlyDependencyContainer container, string injectionId)
		{
			if (!PassesFilter(target))
			{
				return;
			}

			bool canReadUnityObjects = CanReadUnityObjects;
			InjectionRecord record = CreateRecord(InjectionRecordKind.InjectionStarted, target, canReadUnityObjects);
			record.TargetLabel = InjectionTraceText.DescribeTarget(target, canReadUnityObjects);
			record.ContainerName = InjectionTraceText.GetContainerName(container);
			record.InjectionId = injectionId;
			record.ParentGroupId = GetCurrentGroupId();
			Add(record);

			if (openInjections == null)
			{
				openInjections = new Stack<(RecordingInjectionTracer, long, object)>();
			}

			openInjections.Push((this, record.GroupId, target));
		}

		/// <inheritdoc />
		public void OnInjectionCompleted(object target, IReadOnlyDependencyContainer container, string injectionId)
		{
			if ((openInjections != null) && (openInjections.Count > 0))
			{
				(RecordingInjectionTracer tracer, long groupId, object target) innermost = openInjections.Peek();
				if ((innermost.tracer == this) && ReferenceEquals(innermost.target, target))
				{
					openInjections.Pop();
				}
			}
		}

		/// <inheritdoc />
		public void OnMemberInjected(object target, MemberInfo member, object value, BindingOrigin origin)
		{
			if (!PassesFilter(target))
			{
				return;
			}

			bool canReadUnityObjects = CanReadUnityObjects;
			InjectionRecord record = CreateMemberRecord(InjectionRecordKind.MemberInjected, target, member, canReadUnityObjects);
			SetValueAndOrigin(record, value, origin, canReadUnityObjects);
			Add(record);
		}

		/// <inheritdoc />
		public void OnMemberSkipped(object target, MemberInfo member, IReadOnlyDependencyContainer container, InjectionSkipReason reason)
		{
			if (((reason == InjectionSkipReason.InjectionIdMismatch) && !RecordInjectionIdMismatches) || !PassesFilter(target))
			{
				return;
			}

			InjectionRecord record = CreateMemberRecord(InjectionRecordKind.MemberSkipped, target, member, CanReadUnityObjects);
			record.ContainerName = InjectionTraceText.GetContainerName(container);
			record.SkipReason = reason;
			Add(record);
		}

		/// <inheritdoc />
		public void OnParameterInjected(object target, MethodBase method, ParameterInfo parameter, object value, BindingOrigin origin)
		{
			if (!PassesFilter(target))
			{
				return;
			}

			bool canReadUnityObjects = CanReadUnityObjects;
			InjectionRecord record = CreateParameterRecord(InjectionRecordKind.ParameterInjected, target, method, parameter, canReadUnityObjects);
			SetValueAndOrigin(record, value, origin, canReadUnityObjects);
			Add(record);
		}

		/// <inheritdoc />
		public void OnParameterDefaulted(object target, MethodBase method, ParameterInfo parameter, IReadOnlyDependencyContainer container, object value)
		{
			if (!PassesFilter(target))
			{
				return;
			}

			bool canReadUnityObjects = CanReadUnityObjects;
			InjectionRecord record = CreateParameterRecord(InjectionRecordKind.ParameterDefaulted, target, method, parameter, canReadUnityObjects);
			record.ContainerName = InjectionTraceText.GetContainerName(container);
			record.ValueLabel = InjectionTraceText.DescribeValue(value, canReadUnityObjects);
			record.ParameterHasDefaultValue = parameter.HasDefaultValue;
			Add(record);
		}

		private bool CanReadUnityObjects => Thread.CurrentThread.ManagedThreadId == ownerThreadId;

		private bool PassesFilter(object target)
		{
			Func<object, bool> filter = TargetFilter;
			return (filter == null) || filter(target);
		}

		private long GetCurrentGroupId()
		{
			if (openInjections != null)
			{
				// Enumerates from the innermost injection outwards.
				foreach ((RecordingInjectionTracer tracer, long groupId, object target) openInjection in openInjections)
				{
					if (openInjection.tracer == this)
					{
						return openInjection.groupId;
					}
				}
			}

			return 0;
		}

		private InjectionRecord CreateRecord(InjectionRecordKind kind, object target, bool canReadUnityObjects)
		{
			InjectionRecord record = new InjectionRecord
			{
				Kind = kind,
				TimeUtc = DateTime.UtcNow,
				Frame = canReadUnityObjects ? Time.frameCount : -1,
				ThreadId = Thread.CurrentThread.ManagedThreadId,
				IsStaticInjection = target is Type,
				TargetType = (target is Type type) ? type : target?.GetType(),
			};

			record.SetTarget(target);
			return record;
		}

		private InjectionRecord CreateMemberRecord(InjectionRecordKind kind, object target, MemberInfo member, bool canReadUnityObjects)
		{
			InjectionRecord record = CreateRecord(kind, target, canReadUnityObjects);
			record.GroupId = GetCurrentGroupId();
			record.TargetLabel = InjectionTraceText.DescribeTarget(target, canReadUnityObjects);
			record.Member = member;
			record.MemberLabel = member.Name;
			record.RequiredType = InjectionTraceText.GetMemberType(member);
			return record;
		}

		private InjectionRecord CreateParameterRecord(InjectionRecordKind kind, object target, MethodBase method, ParameterInfo parameter, bool canReadUnityObjects)
		{
			InjectionRecord record = CreateRecord(kind, target, canReadUnityObjects);
			record.GroupId = GetCurrentGroupId();

			if (target == null)
			{
				// Constructor parameters: the object doesn't exist yet.
				record.TargetType = method.DeclaringType;
				record.TargetLabel = $"new {method.DeclaringType.Name}";
				record.MemberLabel = $"new {method.DeclaringType.Name}({parameter.Name})";
			}
			else
			{
				record.TargetLabel = InjectionTraceText.DescribeTarget(target, canReadUnityObjects);
				record.MemberLabel = $"{method.Name}({parameter.Name})";
			}

			record.Member = method;
			record.Parameter = parameter;
			record.RequiredType = parameter.ParameterType;
			return record;
		}

		private static void SetValueAndOrigin(InjectionRecord record, object value, BindingOrigin origin, bool canReadUnityObjects)
		{
			record.ValueLabel = InjectionTraceText.DescribeValue(value, canReadUnityObjects);
			record.SetValue(value);
			record.ContainerName = InjectionTraceText.GetContainerName(origin.Container);
			record.BindingType = origin.Binding?.GetType();
			record.Source = origin.Source;
		}

		private void Add(InjectionRecord record)
		{
			lock (bufferLock)
			{
				record.Sequence = ++lastSequence;
				if (record.Kind == InjectionRecordKind.InjectionStarted)
				{
					record.GroupId = record.Sequence;
				}

				if (count < buffer.Length)
				{
					buffer[(first + count) % buffer.Length] = record;
					++count;
				}
				else
				{
					// Full: overwrite the oldest record.
					buffer[first] = record;
					first = (first + 1) % buffer.Length;
				}

				++version;
			}
		}
	}
}
