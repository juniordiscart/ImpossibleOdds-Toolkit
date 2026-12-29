using System;
using UnityEngine;

namespace ImpossibleOdds
{
	/// <summary>
	/// Defines that a MonoBehaviour's script execution should happen before other scripts.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
	public sealed class ExecuteBeforeAttribute : Attribute
	{
		public Type[] ExecuteBefore { get; }

		/// <summary>
		/// The targets are checked when the execution order is applied in the editor: a target that isn't a MonoBehaviour, or the script itself,
		/// is ignored with a warning, while the other targets still apply.
		/// </summary>
		public ExecuteBeforeAttribute(params Type[] executeBefore)
		{
			executeBefore.ThrowIfNull(nameof(executeBefore));
			foreach (Type type in executeBefore)
			{
				if (type == null)
				{
					throw new ArgumentNullException(nameof(executeBefore), "One of the types is null.");
				}
			}

			ExecuteBefore = executeBefore;
		}
	}
}