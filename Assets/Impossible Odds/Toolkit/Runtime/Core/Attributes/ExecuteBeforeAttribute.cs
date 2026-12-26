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

		public ExecuteBeforeAttribute(params Type[] executeBefore)
		{
			executeBefore.ThrowIfNull(nameof(executeBefore));
			foreach (Type type in executeBefore)
			{
				if (type == null)
				{
					throw new ArgumentNullException(nameof(executeBefore), "One of the types is null.");
				}

				if (!typeof(MonoBehaviour).IsAssignableFrom(type))
				{
					throw new ImpossibleOddsException($"The type '{type.Name}' does not derive from {nameof(MonoBehaviour)}.");
				}
			}

			ExecuteBefore = executeBefore;
		}
	}
}