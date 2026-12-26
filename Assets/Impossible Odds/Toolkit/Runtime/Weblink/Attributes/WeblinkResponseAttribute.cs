using System;

namespace ImpossibleOdds.Weblink
{
	[AttributeUsage(AttributeTargets.Class)]
	public abstract class WeblinkResponseAttribute : Attribute, IWeblinkResponseTypeAssociation
	{
		public Type ResponseType { get; }

		public WeblinkResponseAttribute(Type responseType)
		{
			responseType.ThrowIfNull(nameof(responseType));

			if (!typeof(IWeblinkResponse).IsAssignableFrom(responseType))
			{
				throw new WeblinkException($"Type {responseType.Name} does not implement interface {nameof(IWeblinkResponse)}.");
			}

			if (responseType.IsInterface || responseType.IsAbstract)
			{
				throw new WeblinkException($"Type {responseType.Name} is not allowed to be abstract or an interface.");
			}

			ResponseType = responseType;
		}
	}
}