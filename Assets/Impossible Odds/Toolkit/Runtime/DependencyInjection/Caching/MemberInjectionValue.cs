using System.Reflection;

namespace ImpossibleOdds.DependencyInjection
{
	internal readonly struct MemberInjectionValue<TMemberInfo>
	where TMemberInfo : MemberInfo
	{
		public MemberInjectionValue(TMemberInfo member, InjectAttribute[] injectAttributes)
		{
			member.ThrowIfNull(nameof(member));
			injectAttributes.ThrowIfNull(nameof(injectAttributes));
			Member = member;
			Attributes = injectAttributes;
		}

		/// <summary>
		/// The member the attributes are applied to.
		/// </summary>
		public TMemberInfo Member { get; }

		/// <summary>
		/// The injection attributes applied on the member.
		/// </summary>
		public InjectAttribute[] Attributes { get; }

		/// <summary>
		/// Checks whether any of the injection attributes on the member defines the injection identifier,
		/// so that the injection identifiers of multiple attributes on the same member are merged.
		/// </summary>
		/// <param name="injectionId">The injection identifier to check. Null or empty checks for unnamed injection.</param>
		/// <returns>True if the member should be injected for the injection identifier.</returns>
		public bool IsInjectionIdDefined(string injectionId)
		{
			foreach (InjectAttribute attribute in Attributes)
			{
				if (attribute.IsInjectionIdDefined(injectionId))
				{
					return true;
				}
			}

			return false;
		}
	}
}
