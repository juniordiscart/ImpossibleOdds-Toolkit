using System;
using ImpossibleOdds.Internal;

namespace ImpossibleOdds.Weblink
{
	[AttributeUsage(AttributeTargets.Method)]
	[UnityEngine.Scripting.RequireAttributeUsages]
	public abstract class WeblinkResponseCallbackAttribute : PreserveAttribute, IWeblinkResponseTypeAssociation
	{
		public Type ResponseType { get; }

		public WeblinkResponseCallbackAttribute(Type responseType)
		{
			responseType.ThrowIfNull(nameof(responseType));

			if (!typeof(IWeblinkResponse).IsAssignableFrom(responseType))
			{
				throw new WeblinkException($"Type {responseType.Name} does not implement interface {nameof(IWeblinkResponse)}.");
			}

			ResponseType = responseType;
		}
	}
}