using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization
{
	/// <summary>
	/// Null value handling feature interface, to define whether members with a null value are written or left out of the data.
	/// </summary>
	public interface INullValueHandlingFeature : ISerializationFeature
	{
		/// <summary>
		/// How null values are written for members that don't define a handling of their own, and for values without a member, e.g. the properties of anonymous objects.
		/// Either <see cref="NullValueHandling.Include"/> or <see cref="NullValueHandling.Ignore"/>.
		/// </summary>
		NullValueHandling DefaultHandling
		{
			get;
		}

		/// <summary>
		/// Get how a null value of the member is written: the member's own handling, or the default handling when it doesn't define one.
		/// </summary>
		/// <param name="member">The member with a null value.</param>
		/// <returns>Either <see cref="NullValueHandling.Include"/> or <see cref="NullValueHandling.Ignore"/>.</returns>
		NullValueHandling GetHandling(ISerializableMember member);
	}
}
