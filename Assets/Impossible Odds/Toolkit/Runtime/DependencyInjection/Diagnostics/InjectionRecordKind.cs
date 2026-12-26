namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// What an <see cref="InjectionRecord"/> describes.
	/// </summary>
	public enum InjectionRecordKind
	{
		/// <summary>
		/// An object, or the static members of a type, started being injected. Other records of the injection refer to it through their group id.
		/// </summary>
		InjectionStarted,
		/// <summary>
		/// A field or property got a value.
		/// </summary>
		MemberInjected,
		/// <summary>
		/// A field, property or method was left untouched.
		/// </summary>
		MemberSkipped,
		/// <summary>
		/// A parameter of a method or constructor got a value.
		/// </summary>
		ParameterInjected,
		/// <summary>
		/// A parameter of a method or constructor had no binding and got a default value.
		/// </summary>
		ParameterDefaulted,
	}
}
