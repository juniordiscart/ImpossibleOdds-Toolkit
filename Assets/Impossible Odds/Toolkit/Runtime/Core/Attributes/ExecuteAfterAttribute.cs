using System;
using UnityEngine;

namespace ImpossibleOdds
{
	/// <summary>
	/// Defines that a MonoBehaviour's script execution should happen after other scripts.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
	public sealed class ExecuteAfterAttribute : Attribute
	{
		public Type[] ExecuteAfter { get; }

		/// <summary>
		/// The targets are checked when the execution order is applied in the editor: a target that isn't a MonoBehaviour, or the script itself,
		/// is ignored with a warning, while the other targets still apply.
		/// </summary>
		public ExecuteAfterAttribute(params Type[] executeAfter)
		{
			executeAfter.ThrowIfNull(nameof(executeAfter));
			foreach (Type type in executeAfter)
			{
				if (type == null)
				{
					throw new ArgumentNullException(nameof(executeAfter), "One of the types is null.");
				}
			}

			ExecuteAfter = executeAfter;
		}
	}
}