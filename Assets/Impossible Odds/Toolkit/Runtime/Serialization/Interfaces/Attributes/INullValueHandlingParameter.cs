namespace ImpossibleOdds.Serialization
{
	/// <summary>
	/// Implemented by member attributes that can override how a null value of the member is written.
	/// </summary>
	public interface INullValueHandlingParameter
	{
		/// <summary>
		/// How a null value of the member is written. <see cref="NullValueHandling.Default"/> uses the handling of the serialization definition.
		/// </summary>
		NullValueHandling NullValueHandling
		{
			get;
		}
	}
}
