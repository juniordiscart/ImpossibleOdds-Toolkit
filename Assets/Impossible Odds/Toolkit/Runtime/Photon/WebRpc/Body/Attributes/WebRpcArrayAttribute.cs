using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class WebRpcArrayAttribute : PreserveAttribute, ISequenceTypeObject
	{ }
}