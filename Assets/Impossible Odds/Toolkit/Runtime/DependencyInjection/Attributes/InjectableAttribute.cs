using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Defines that a class is injectable.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class InjectableAttribute : PreserveAttribute
	{ }
}