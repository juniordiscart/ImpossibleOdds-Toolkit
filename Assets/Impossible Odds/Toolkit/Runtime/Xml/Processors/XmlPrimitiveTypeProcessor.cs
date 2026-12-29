using System;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	/// <summary>
	/// A primitive type processor that also reads infinity as XML writes it: INF and -INF, the notation of XML Schema.
	/// Without it, XML can't read back an infinite float or double value it wrote itself.
	/// </summary>
	public class XmlPrimitiveTypeProcessor : PrimitiveTypeProcessor
	{
		private const string PositiveInfinity = "INF";
		private const string NegativeInfinity = "-INF";

		/// <inheritdoc />
		protected override object Deserialize(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			if ((dataToDeserialize is string text) && ((targetType == typeof(float)) || (targetType == typeof(double))))
			{
				switch (text.Trim())
				{
					case PositiveInfinity:
						return (targetType == typeof(float)) ? float.PositiveInfinity : (object)double.PositiveInfinity;
					case NegativeInfinity:
						return (targetType == typeof(float)) ? float.NegativeInfinity : (object)double.NegativeInfinity;
				}
			}

			return base.Deserialize(targetType, dataToDeserialize, context);
		}
	}
}
