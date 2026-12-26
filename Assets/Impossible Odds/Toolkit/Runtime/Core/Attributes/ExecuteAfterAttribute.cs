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

		public ExecuteAfterAttribute(params Type[] executeAfter)
		{
			executeAfter.ThrowIfNull(nameof(executeAfter));
			foreach (Type type in executeAfter)
			{
				if (type == null)
				{
					throw new ArgumentNullException(nameof(executeAfter), "One of the types is null.");
				}

				if (!typeof(MonoBehaviour).IsAssignableFrom(type))
				{
					throw new ImpossibleOddsException($"The type '{type.Name}' does not derive from {nameof(MonoBehaviour)}.");
				}
			}

			ExecuteAfter = executeAfter;
		}
	}
}