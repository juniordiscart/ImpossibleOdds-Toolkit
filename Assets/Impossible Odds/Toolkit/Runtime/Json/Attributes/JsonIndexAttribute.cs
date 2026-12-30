using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Json
{
	[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public sealed class JsonIndexAttribute : PreserveAttribute, ISequenceParameter
	{
		/// <inheritdoc />
		public int Index { get; }

		public JsonIndexAttribute(int index)
		{
			if (index < 0)
			{
				throw new ArgumentOutOfRangeException($"Index should be greater than 0. {index} given.");
			}

			Index = index;
		}
	}
}