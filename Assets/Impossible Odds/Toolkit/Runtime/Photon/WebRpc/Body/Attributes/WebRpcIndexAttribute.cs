using System;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Photon.WebRpc
{
	[AttributeUsage(AttributeTargets.Field)]
	public sealed class WebRpcIndexAttribute : Attribute, ISequenceParameter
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