using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Defines a static method as a global dependency scope installer.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class GlobalScopeInstallerAttribute : PreserveAttribute
	{
		public int InstallPriority { get; }

		public GlobalScopeInstallerAttribute()
		{ }

		public GlobalScopeInstallerAttribute(int installPriority)
		{
			InstallPriority = installPriority;
		}
	}
}