using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	public sealed class RequiredSerializableMember : IRequiredSerializableMember
	{
		public RequiredSerializableMember(MemberInfo member, IRequiredParameter requiredAttribute)
		{
			member.ThrowIfNull(nameof(member));
			requiredAttribute.ThrowIfNull(nameof(requiredAttribute));

			Member = member;
			RequiredParameterAttribute = requiredAttribute;
		}

		/// <inheritdoc />
		public MemberInfo Member { get; }

		/// <inheritdoc />
		public IRequiredParameter RequiredParameterAttribute { get; }
	}
}
