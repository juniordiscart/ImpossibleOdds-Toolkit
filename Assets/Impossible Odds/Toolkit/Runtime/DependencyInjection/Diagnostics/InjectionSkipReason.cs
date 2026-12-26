namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Why an injectable member was left untouched during injection.
	/// </summary>
	public enum InjectionSkipReason
	{
		/// <summary>
		/// The container has no binding for the member's type.
		/// </summary>
		NoBinding,
		/// <summary>
		/// The member is not marked for the injection identifier that is used.
		/// </summary>
		InjectionIdMismatch,
		/// <summary>
		/// The static member was already injected earlier in the same run, through another type.
		/// </summary>
		StaticMemberAlreadyInjected,
	}
}
