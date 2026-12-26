using System;
using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	/// <summary>
	/// Interface for caching common info of a serializable member of an object.
	/// </summary>
	public interface ISerializableMember
	{
		/// <summary>
		/// The field or property this member pertains to.
		/// </summary>
		MemberInfo Member
		{
			get;
		}

		/// <summary>
		/// The serialization attribute applied on the member.
		/// </summary>
		Attribute Attribute
		{
			get;
		}

		/// <summary>
		/// Type of value the member stores.
		/// </summary>
		Type MemberType
		{
			get;
		}

		/// <summary>
		/// Get the value of the member that is defined on the source object.
		/// </summary>
		/// <param name="source">The source object to retrieve the value of the member from.</param>
		/// <returns>The value of the member of the source object.</returns>
		object GetValue(object source);

		/// <summary>
		/// Set the value of the member that is defined on the source object.
		/// </summary>
		/// <param name="source">The source object onto which the value should be set.</param>
		/// <param name="value">The value to be set on the object.</param>
		void SetValue(object source, object value);
	}
}
