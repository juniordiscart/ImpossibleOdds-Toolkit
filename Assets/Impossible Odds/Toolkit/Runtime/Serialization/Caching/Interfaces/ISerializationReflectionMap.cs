using System;
using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	public interface ISerializationReflectionMap
	{
		/// <summary>
		/// The type the reflection map applies to.
		/// </summary>
		Type Type
		{
			get;
		}

		/// <summary>
		/// Get the type resolve parameters that relate to this type: those that resolve to this type or one of its base types (to insert type information when serializing),
		/// and those that resolve to one of its sub-types (to find the type when deserializing). Parameters may be declared on this type, its base types, its interfaces, or its sub-types.
		/// </summary>
		/// <param name="attributeType">Type of the type resolve parameter to look for.</param>
		/// <returns>All type resolve parameters that match the type requirement.</returns>
		ITypeResolutionParameter[] GetTypeResolutionParameters(Type attributeType);

		/// <summary>
		/// Checks whether this type, or one of its base types, is marked with the attribute.
		/// </summary>
		/// <param name="attributeType">Type of the attribute to look for.</param>
		/// <returns>True if the type is marked with the attribute, false otherwise.</returns>
		bool IsMarkedWith(Type attributeType);

		/// <summary>
		/// Get all serializable members on this type with the defined attribute.
		/// </summary>
		/// <param name="attributeType">The serialization attribute to filter for.</param>
		/// <returns>All members with the serialization attribute defined.</returns>
		ISerializableMember[] GetSerializableMembers(Type attributeType);

		/// <summary>
		/// Get all serializable members on this type with the defined attribute, of which at most one member writes to each location (key or index) in the serialized data.
		/// When multiple members across the type chain write to the same location, the one on the most concrete type is kept.
		/// </summary>
		/// <param name="attributeType">The serialization attribute to filter for.</param>
		/// <returns>All unique members with the serialization attribute defined.</returns>
		ISerializableMember[] GetUniqueSerializableMembers(Type attributeType);

		/// <summary>
		/// Checks whether the member is considered to be required during (de)serialization.
		/// </summary>
		/// <param name="member">The member to check for.</param>
		/// <param name="attributeType">The type of the attribute that denotes the member is required.</param>
		/// <returns>True if the member is considered to be a required, false otherwise.</returns>
		bool IsMemberRequired(MemberInfo member, Type attributeType);

		/// <summary>
		/// Tries to retrieve the required information about the given member.
		/// </summary>
		/// <param name="member">The member for which to try and get the required information.</param>
		/// <param name="attributeType">The type of attribute that denotes the member is required.</param>
		/// <param name="requiredMemberInfo">The required member information.</param>
		/// <returns>True if the required information was found, false otherwise.</returns>
		bool TryGetRequiredMemberInfo(MemberInfo member, Type attributeType, out IRequiredSerializableMember requiredMemberInfo);

		/// <summary>
		/// Get all serialization callback methods decorated with the given attribute type.
		/// </summary>
		/// <param name="attributeType">The attribute type denoting a callback method.</param>
		/// <returns>All callback methods decorated with the callback attribute.</returns>
		ISerializationCallback[] GetSerializationCallbackMethods(Type attributeType);
	}
}