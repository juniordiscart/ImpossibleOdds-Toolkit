using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	public interface IRequiredSerializableMember
	{
		/// <summary>
		/// The field or property that is required.
		/// </summary>
		MemberInfo Member
		{
			get;
		}

		/// <summary>
		/// The attribute applied to the member that marks it as being required.
		/// </summary>
		IRequiredParameter RequiredParameterAttribute
		{
			get;
		}
	}
}
