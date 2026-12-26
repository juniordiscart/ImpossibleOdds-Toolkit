using System;
using System.Reflection;

namespace ImpossibleOdds.Serialization.Caching
{
	public sealed class SerializableField : ISerializableMember
	{
		public SerializableField(FieldInfo field, Attribute serializationAttribute)
		{
			field.ThrowIfNull(nameof(field));
			serializationAttribute.ThrowIfNull(nameof(serializationAttribute));

			Field = field;
			Attribute = serializationAttribute;
		}

		/// <summary>
		/// The field this member pertains to.
		/// </summary>
		public FieldInfo Field { get; }

		/// <inheritdoc />
		public MemberInfo Member => Field;

		/// <inheritdoc />
		public Attribute Attribute { get; }

		/// <inheritdoc />
		public Type MemberType => Field.FieldType;

		/// <inheritdoc />
		public object GetValue(object source)
		{
			return Field.GetValue(source);
		}

		/// <inheritdoc />
		public void SetValue(object source, object value)
		{
			Field.SetValue(source, value);
		}
	}
}
