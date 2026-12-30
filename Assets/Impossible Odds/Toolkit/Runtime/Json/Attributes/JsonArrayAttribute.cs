using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Json
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class JsonArrayAttribute : PreserveAttribute, ISequenceTypeObject
	{ }
}