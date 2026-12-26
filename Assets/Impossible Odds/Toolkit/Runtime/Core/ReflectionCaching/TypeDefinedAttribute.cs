using System;

namespace ImpossibleOdds.ReflectionCaching
{
	/// <summary>
	/// An attribute, together with the type on which it is defined.
	/// </summary>
	public readonly struct TypeDefinedAttribute
	{
		/// <summary>
		/// The type on which the attribute is defined.
		/// </summary>
		public Type DeclaringType { get; }

		/// <summary>
		/// The attribute defined on the type.
		/// </summary>
		public Attribute Attribute { get; }

		public TypeDefinedAttribute(Type declaringType, Attribute attribute)
		{
			DeclaringType = declaringType;
			Attribute = attribute;
		}
	}
}
