using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	public abstract class UnityPrimitiveXmlElementsProcessor<TPrimitive> : ISerializationProcessor, IDeserializationProcessor
	{
		public abstract string[] Keys { get; }

		/// <inheritdoc />
		public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			if (!CanSerialize(objectToSerialize, context.Definition))
			{
				result = null;
				return false;
			}

			result = Serialize((TPrimitive)objectToSerialize);
			return true;
		}

		/// <inheritdoc />
		public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			if (!CanDeserialize(targetType, dataToDeserialize, context.Definition))
			{
				result = null;
				return false;
			}

			XElement xmlData = (XElement)dataToDeserialize;
			ThrowIfComponentIsNil(xmlData);
			try
			{
				result = Deserialize(xmlData);
			}
			catch (Exception e) when ((e is FormatException) || (e is OverflowException))
			{
				// The components are read as XML numbers, which refuse fractions, values out of range and text that isn't a number.
				throw new SerializationException($"A value of type {typeof(TPrimitive).Name} can't be deserialized, as one of its components isn't a valid number for it.", e);
			}

			return true;
		}

		/// <summary>
		/// Like any other value type, a component can't hold a null value. Checked here, so that it's reported as such rather than as a format error.
		/// </summary>
		private void ThrowIfComponentIsNil(XElement xmlData)
		{
			foreach (string key in Keys)
			{
				if (XmlUtilities.IsNil(xmlData.Element(key)))
				{
					throw new SerializationException($"A value of type {typeof(TPrimitive).Name} can't be deserialized, as its component '{key}' is null.");
				}
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return (definition is IXmlSerializationDefinition) && (objectToSerialize is TPrimitive);
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			if (!(definition is IXmlSerializationDefinition) || !typeof(TPrimitive).IsAssignableFrom(targetType) || !(dataToDeserialize is XElement element))
			{
				return false;
			}

			// A loop rather than a lambda, as a lambda capturing the element allocates on every call, even when the type doesn't match.
			foreach (string key in Keys)
			{
				if (element.Element(key) == null)
				{
					return false;
				}
			}

			return true;
		}
		
		/// <summary>
		/// Creates the element holding the serialized value. It is named after the type for now:
		/// the caller gives it its final name, e.g. that of the member it is stored in.
		/// An XML element can't be created without a name.
		/// </summary>
		protected XElement CreateElement()
		{
			return new XElement(typeof(TPrimitive).Name);
		}

		protected abstract XElement Serialize(TPrimitive value);
		protected abstract TPrimitive Deserialize(XElement xmlData);
	}
}