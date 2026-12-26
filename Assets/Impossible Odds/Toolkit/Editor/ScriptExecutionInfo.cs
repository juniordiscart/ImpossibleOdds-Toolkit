using System;
using System.Collections.Generic;
using UnityEditor;

namespace ImpossibleOdds
{
	/// <summary>
	/// A script with its execution order value and the scripts it should execute before and after.
	/// </summary>
	internal sealed class ScriptExecutionInfo
	{
		private readonly HashSet<ScriptExecutionInfo> executeBefore = new HashSet<ScriptExecutionInfo>();
		private readonly HashSet<ScriptExecutionInfo> executeAfter = new HashSet<ScriptExecutionInfo>();
		private int order;

		public MonoScript MonoScript { get; }

		public Type Type { get; }

		public bool IsFixedOrder { get; }

		public int Order
		{
			get => order;
			set
			{
				if (IsFixedOrder)
				{
					throw new ImpossibleOddsException($"Cannot change the execution order of {Type.Name} because it is fixed.");
				}

				order = value;
			}
		}

		/// <summary>
		/// The scripts that should execute after this one.
		/// </summary>
		public IReadOnlyCollection<ScriptExecutionInfo> ExecuteBefore => executeBefore;

		/// <summary>
		/// The scripts that should execute before this one.
		/// </summary>
		public IReadOnlyCollection<ScriptExecutionInfo> ExecuteAfter => executeAfter;

		public bool HasDependencies => (executeBefore.Count > 0) || (executeAfter.Count > 0);

		public ScriptExecutionInfo(MonoScript monoScript, Type type, int order, bool isFixedOrder = false)
		{
			type.ThrowIfNull(nameof(type));

			MonoScript = monoScript;
			Type = type;
			IsFixedOrder = isFixedOrder;
			this.order = order;
		}

		/// <summary>
		/// Declares that this script should execute before the other script.
		/// </summary>
		public void AddExecuteBefore(ScriptExecutionInfo other)
		{
			other.ThrowIfNull(nameof(other));
			if (other == this)
			{
				throw new ImpossibleOddsException($"{Type.Name} cannot execute before or after itself.");
			}

			executeBefore.Add(other);
			other.executeAfter.Add(this);
		}
	}
}
