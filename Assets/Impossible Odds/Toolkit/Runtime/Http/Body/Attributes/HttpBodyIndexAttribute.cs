using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Http
{
	[AttributeUsage(AttributeTargets.Field)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class HttpBodyIndexAttribute : PreserveAttribute, ISequenceParameter
	{
		public int Index { get; }

		public HttpBodyIndexAttribute(int index)
		{
			if (index < 0)
			{
				throw new ArgumentOutOfRangeException($"Index should be greater than 0. {index} given.");
			}

			Index = index;
		}
	}
}