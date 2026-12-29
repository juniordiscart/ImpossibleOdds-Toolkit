namespace ImpossibleOdds.Serialization
{
	/// <summary>
	/// How a member with a null value is written. Reading isn't affected by it: a null value in the data is assigned to the member,
	/// and a value missing from the data leaves the member untouched.
	/// </summary>
	public enum NullValueHandling
	{
		/// <summary>
		/// Only valid on a member: use the null value handling of the serialization definition.
		/// </summary>
		Default = 0,
		/// <summary>
		/// The member is written with a null value.
		/// </summary>
		Include,
		/// <summary>
		/// The member is left out of the data.
		/// </summary>
		Ignore
	}
}
