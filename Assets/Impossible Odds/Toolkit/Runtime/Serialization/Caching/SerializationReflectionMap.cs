using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds.Serialization.Caching
{
	/// <summary>
	/// Caches the serialization related reflection data of a type. Each result is computed once per attribute type.
	/// </summary>
	public sealed class SerializationReflectionMap : ISerializationReflectionMap
	{
		private const MemberTypes SerializableMemberTypes = MemberTypes.Field | MemberTypes.Property;

		private readonly ConcurrentDictionary<Type, bool> markings = new ConcurrentDictionary<Type, bool>();
		private readonly ConcurrentDictionary<Type, ITypeResolutionParameter[]> typeResolutionParameters = new ConcurrentDictionary<Type, ITypeResolutionParameter[]>();
		private readonly ConcurrentDictionary<Type, ISerializableMember[]> serializableMembers = new ConcurrentDictionary<Type, ISerializableMember[]>();
		private readonly ConcurrentDictionary<Type, ISerializableMember[]> uniqueSerializableMembers = new ConcurrentDictionary<Type, ISerializableMember[]>();
		private readonly ConcurrentDictionary<Type, ISerializationCallback[]> serializationCallbacks = new ConcurrentDictionary<Type, ISerializationCallback[]>();
		private readonly ConcurrentDictionary<Type, Dictionary<MemberInfo, IRequiredSerializableMember>> requiredMembers = new ConcurrentDictionary<Type, Dictionary<MemberInfo, IRequiredSerializableMember>>();

		public SerializationReflectionMap(Type type)
		{
			type.ThrowIfNull(nameof(type));
			Type = type;
		}

		/// <inheritdoc />
		public Type Type { get; }

		/// <inheritdoc />
		public bool IsMarkedWith(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));

			// Cached, as checking for an attribute allocates on Mono when the type isn't marked with it.
			if (!markings.TryGetValue(attributeType, out bool result))
			{
				result = markings.GetOrAdd(attributeType, Attribute.IsDefined(Type, attributeType, true));
			}

			return result;
		}

		/// <inheritdoc />
		public ITypeResolutionParameter[] GetTypeResolutionParameters(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));
			if (!typeResolutionParameters.TryGetValue(attributeType, out ITypeResolutionParameter[] result))
			{
				result = typeResolutionParameters.GetOrAdd(attributeType, FindTypeResolutionParameters(attributeType));
			}

			return result;
		}

		/// <inheritdoc />
		public ISerializableMember[] GetSerializableMembers(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));
			if (!serializableMembers.TryGetValue(attributeType, out ISerializableMember[] result))
			{
				result = serializableMembers.GetOrAdd(attributeType, FindSerializableMembers(attributeType));
			}

			return result;
		}

		/// <inheritdoc />
		public ISerializableMember[] GetUniqueSerializableMembers(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));
			if (!uniqueSerializableMembers.TryGetValue(attributeType, out ISerializableMember[] result))
			{
				result = uniqueSerializableMembers.GetOrAdd(attributeType, FindUniqueSerializableMembers(attributeType));
			}

			return result;
		}

		/// <inheritdoc />
		public ISerializationCallback[] GetSerializationCallbackMethods(Type attributeType)
		{
			attributeType.ThrowIfNull(nameof(attributeType));
			if (!serializationCallbacks.TryGetValue(attributeType, out ISerializationCallback[] result))
			{
				result = serializationCallbacks.GetOrAdd(attributeType, FindSerializationCallbacks(attributeType));
			}

			return result;
		}

		/// <inheritdoc />
		public bool IsMemberRequired(MemberInfo member, Type attributeType)
		{
			return TryGetRequiredMemberInfo(member, attributeType, out _);
		}

		/// <inheritdoc />
		public bool TryGetRequiredMemberInfo(MemberInfo member, Type attributeType, out IRequiredSerializableMember requiredMemberInfo)
		{
			member.ThrowIfNull(nameof(member));
			attributeType.ThrowIfNull(nameof(attributeType));

			if (!requiredMembers.TryGetValue(attributeType, out Dictionary<MemberInfo, IRequiredSerializableMember> result))
			{
				result = requiredMembers.GetOrAdd(attributeType, FindRequiredMembers(attributeType));
			}

			return result.TryGetValue(member, out requiredMemberInfo);
		}

		private ISerializableMember[] FindSerializableMembers(Type attributeType)
		{
			List<ISerializableMember> result = new List<ISerializableMember>();
			foreach (MemberInfo member in TypeReflectionUtilities.FindAllMembersWithAttribute(Type, attributeType, false, SerializableMemberTypes))
			{
				foreach (Attribute attribute in Attribute.GetCustomAttributes(member, attributeType, true))
				{
					result.Add((member is FieldInfo field) ? new SerializableField(field, attribute) : new SerializableProperty((PropertyInfo)member, attribute));
				}
			}

			return result.ToArray();
		}

		private ISerializableMember[] FindUniqueSerializableMembers(Type attributeType)
		{
			ISerializableMember[] members = GetSerializableMembers(attributeType);
			List<ISerializableMember> result = new List<ISerializableMember>(members.Length);
			Dictionary<object, int> locations = new Dictionary<object, int>(members.Length);

			foreach (ISerializableMember member in members)
			{
				object location = GetSerializationLocation(member);
				if (location == null)
				{
					result.Add(member);
				}
				else if (!locations.TryGetValue(location, out int index))
				{
					locations.Add(location, result.Count);
					result.Add(member);
				}
				else if (member.Member.DeclaringType.IsSubclassOf(result[index].Member.DeclaringType))
				{
					result[index] = member;
				}
			}

			return result.ToArray();
		}

		private ISerializationCallback[] FindSerializationCallbacks(Type attributeType)
		{
			List<ISerializationCallback> result = new List<ISerializationCallback>();
			foreach (MemberInfo method in TypeReflectionUtilities.FindAllMembersWithAttribute(Type, attributeType, false, MemberTypes.Method))
			{
				foreach (Attribute attribute in Attribute.GetCustomAttributes(method, attributeType, true))
				{
					result.Add(new SerializationCallbackMethod((MethodInfo)method, attribute));
				}
			}

			return result.ToArray();
		}

		private Dictionary<MemberInfo, IRequiredSerializableMember> FindRequiredMembers(Type attributeType)
		{
			// The dictionary is only read from once it is cached, which is safe across threads.
			Dictionary<MemberInfo, IRequiredSerializableMember> result = new Dictionary<MemberInfo, IRequiredSerializableMember>();
			foreach (MemberInfo member in TypeReflectionUtilities.FindAllMembersWithAttribute(Type, attributeType, false, SerializableMemberTypes))
			{
				if (Attribute.GetCustomAttribute(member, attributeType, true) is IRequiredParameter requiredParameter)
				{
					result[member] = new RequiredSerializableMember(member, requiredParameter);
				}
			}

			return result;
		}

		private ITypeResolutionParameter[] FindTypeResolutionParameters(Type attributeType)
		{
			List<ITypeResolutionParameter> result = new List<ITypeResolutionParameter>();

			// Declared on this type, its base types and its interfaces.
			foreach (TypeDefinedAttribute typeAttribute in TypeReflectionUtilities.FindAllTypeDefinedAttributes(Type, attributeType, true))
			{
				AddTypeResolutionParameter(typeAttribute.DeclaringType, typeAttribute.Attribute);
			}

			// Declared on any of its sub-types.
			foreach (TypeDefinedAttribute typeAttribute in TypeReflectionUtilities.FindAllTypesWithAttribute(attributeType))
			{
				if ((typeAttribute.DeclaringType != Type) && Type.IsAssignableFrom(typeAttribute.DeclaringType))
				{
					AddTypeResolutionParameter(typeAttribute.DeclaringType, typeAttribute.Attribute);
				}
			}

			return result.ToArray();

			void AddTypeResolutionParameter(Type declaringType, Attribute attribute)
			{
				if (!(attribute is ITypeResolutionParameter parameter))
				{
					return;
				}

				if (!declaringType.IsAssignableFrom(parameter.Target))
				{
					// Declared on a sub-type, referring back to one of its base types: the declaring type is the one that is resolved to.
					if (!parameter.Target.IsAssignableFrom(declaringType))
					{
						return;
					}

					parameter = parameter switch
					{
						ILookupTypeResolutionParameter lookupParameter => new InvertedLookupTypeResolutionParameter(declaringType, lookupParameter),
						ISequenceTypeResolutionParameter sequenceParameter => new InvertedSequenceTypeResolutionParameter(declaringType, sequenceParameter),
						_ => new InvertedTypeResolutionParameter(declaringType, parameter)
					};
				}

				// Only keep the parameters that resolve to a type related to this one.
				if (Type.IsAssignableFrom(parameter.Target) || parameter.Target.IsAssignableFrom(Type))
				{
					result.Add(parameter);
				}
			}
		}

		/// <summary>
		/// Gets the location in the serialized data a member writes to: its attribute type combined with its key or index.
		/// Members that do not define such a location are never considered to write to the same location.
		/// </summary>
		private static object GetSerializationLocation(ISerializableMember member)
		{
			switch (member.Attribute)
			{
				case ILookupParameter lookupParameter:
					object key = lookupParameter.Key;
					bool hasKey = (key != null) && !((key is string keyStr) && (keyStr.Length == 0));
					return (member.Attribute.GetType(), hasKey ? key : member.Member.Name);
				case ISequenceParameter sequenceParameter:
					return (member.Attribute.GetType(), sequenceParameter.Index);
				default:
					return null;
			}
		}
	}
}
