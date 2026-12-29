using System;
using System.Reflection;
using ImpossibleOdds.ReflectionCaching;

namespace ImpossibleOdds.Serialization.Caching
{
	public sealed class SerializableProperty : ISerializableMember
	{
		private readonly MethodInfo getMethod;
		private readonly MethodInfo setMethod;
		private bool missingAccessorReported = false;

		public SerializableProperty(PropertyInfo property, Attribute serializationAttribute)
		{
			property.ThrowIfNull(nameof(property));
			serializationAttribute.ThrowIfNull(nameof(serializationAttribute));

			Property = property;
			Attribute = serializationAttribute;
			getMethod = FindAccessor(property, p => p.GetGetMethod(true));
			setMethod = FindAccessor(property, p => p.GetSetMethod(true));
		}

		/// <summary>
		/// The property this member pertains to.
		/// </summary>
		public PropertyInfo Property { get; }

		/// <inheritdoc />
		public MemberInfo Member => Property;

		/// <inheritdoc />
		public Attribute Attribute { get; }

		/// <inheritdoc />
		public Type MemberType => Property.PropertyType;

		/// <inheritdoc />
		public object GetValue(object source)
		{
			if (getMethod != null)
			{
				return SerializationUtilities.InvokeMember(getMethod, source, null);
			}

			ReportMissingAccessor("getter", "The value cannot be retrieved. A default value is returned instead.");
			return SerializationUtilities.GetDefaultValue(MemberType);
		}

		/// <inheritdoc />
		public void SetValue(object source, object value)
		{
			if (setMethod != null)
			{
				SerializationUtilities.InvokeMember(setMethod, source, new object[] { value });
			}
			else
			{
				ReportMissingAccessor("setter", "No value will be set.");
			}
		}

		/// <summary>
		/// An overriding property only reports the accessors it overrides itself. The others are searched for on the base types.
		/// </summary>
		private static MethodInfo FindAccessor(PropertyInfo property, Func<PropertyInfo, MethodInfo> getAccessor)
		{
			MethodInfo accessor = getAccessor(property);
			if (accessor != null)
			{
				return accessor;
			}

			MethodInfo otherAccessor = property.GetMethod ?? property.SetMethod;
			if ((otherAccessor == null) || !otherAccessor.IsVirtual)
			{
				return null;
			}

			const BindingFlags bindingFlags = TypeReflectionUtilities.DefaultBindingFlags | BindingFlags.DeclaredOnly;
			for (Type type = property.DeclaringType.BaseType; type != null; type = type.BaseType)
			{
				PropertyInfo baseProperty = type.GetProperty(property.Name, bindingFlags, null, property.PropertyType, Type.EmptyTypes, null);
				accessor = (baseProperty != null) ? getAccessor(baseProperty) : null;
				if (accessor != null)
				{
					return accessor;
				}
			}

			return null;
		}

		private void ReportMissingAccessor(string accessor, string consequence)
		{
			// Only report it once, rather than on each (de)serialization.
			if (!missingAccessorReported)
			{
				missingAccessorReported = true;
				Log.Warning($"No {accessor} has been defined for property {Property.Name} of type {Property.DeclaringType.Name}. {consequence}");
			}
		}
	}
}
