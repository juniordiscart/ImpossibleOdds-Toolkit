using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Xml
{
	[AttributeUsage(AttributeTargets.Method)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class OnXmlDeserializingAttribute : PreserveAttribute
	{ }
}