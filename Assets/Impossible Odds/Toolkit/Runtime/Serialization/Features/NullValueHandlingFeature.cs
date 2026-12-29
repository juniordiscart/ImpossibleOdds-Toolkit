using System;
using ImpossibleOdds.Serialization.Caching;

namespace ImpossibleOdds.Serialization
{
	/// <summary>
	/// Null value handling feature, of which the default handling can be overridden per member by member attributes that implement <see cref="INullValueHandlingParameter"/>.
	/// </summary>
	public class NullValueHandlingFeature : INullValueHandlingFeature
	{
		private NullValueHandling defaultHandling = NullValueHandling.Include;

		/// <inheritdoc />
		/// <remarks><see cref="NullValueHandling.Include"/> by default.</remarks>
		public NullValueHandling DefaultHandling
		{
			get => defaultHandling;
			set
			{
				if ((value != NullValueHandling.Include) && (value != NullValueHandling.Ignore))
				{
					throw new ArgumentOutOfRangeException(nameof(value), value, $"The default null value handling must be either {nameof(NullValueHandling.Include)} or {nameof(NullValueHandling.Ignore)}.");
				}

				defaultHandling = value;
			}
		}

		public NullValueHandlingFeature()
		{ }

		public NullValueHandlingFeature(NullValueHandling defaultHandling)
		{
			DefaultHandling = defaultHandling;
		}

		/// <inheritdoc />
		public NullValueHandling GetHandling(ISerializableMember member)
		{
			member.ThrowIfNull(nameof(member));

			return
				((member.Attribute is INullValueHandlingParameter parameter) && (parameter.NullValueHandling != NullValueHandling.Default)) ?
					parameter.NullValueHandling :
					defaultHandling;
		}
	}
}
