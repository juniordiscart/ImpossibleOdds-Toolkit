using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Json
{
	[AttributeUsage(AttributeTargets.Method)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class OnJsonDeserializingAttribute : PreserveAttribute
	{ }
}