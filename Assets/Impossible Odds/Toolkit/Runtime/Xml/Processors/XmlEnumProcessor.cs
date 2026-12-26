using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	public class XmlEnumProcessor : EnumProcessor
	{
		/// <inheritdoc />
		public override bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return (definition is IXmlSerializationDefinition) && base.CanSerialize(objectToSerialize, definition);
		}

		/// <inheritdoc />
		protected override object Deserialize(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			// If the provided value is an XElement, then extract its value to be processed to an enum value.
			if (dataToDeserialize is XElement xElement)
			{
				dataToDeserialize = xElement.Value;
			}

			return base.Deserialize(targetType, dataToDeserialize, context);
		}

		/// <inheritdoc />
		public override bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			// Reading the value of an element joins the text of all its child nodes, so only do so for an enum.
			if (!(definition is IXmlSerializationDefinition) || !targetType.IsEnum)
			{
				return false;
			}

			// If the provided value is an XElement, then extract its value to be processed to an enum value.
			if (dataToDeserialize is XElement xElement)
			{
				dataToDeserialize = xElement.Value;
			}

			return base.CanDeserialize(targetType, dataToDeserialize, definition);
		}
	}
}