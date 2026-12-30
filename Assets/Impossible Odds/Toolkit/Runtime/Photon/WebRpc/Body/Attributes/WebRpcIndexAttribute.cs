using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Field)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class WebRpcIndexAttribute : PreserveAttribute, ISequenceParameter
	{
		public int Index { get; }

		public WebRpcIndexAttribute(int index)
		{
			if (index < 0)
			{
				throw new ArgumentException($"Index should be greater than 0. {index} given.");
			}

			Index = index;
		}
	}
}