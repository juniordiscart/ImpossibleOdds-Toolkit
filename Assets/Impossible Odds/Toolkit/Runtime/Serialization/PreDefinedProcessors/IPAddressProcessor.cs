using System;
using System.Net;
using System.Net.Sockets;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor specifically to process IP address values, e.g. "192.168.0.1" or "::1".
	/// Values are serialized to their string representation, unless the serialization definition supports the type directly.
	/// </summary>
	public class IPAddressProcessor : ISerializationProcessor, IDeserializationProcessor
	{
		/// <inheritdoc />
		public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
		{
			if (!CanSerialize(objectToSerialize, context.Definition))
			{
				result = null;
				return false;
			}

			result = Serialize(objectToSerialize, context);
			return true;
		}

		/// <summary>
		/// Serialize the object, which this processor accepts.
		/// </summary>
		protected virtual object Serialize(object objectToSerialize, in SerializationContext context)
		{
			return context.Definition.SupportedTypes.Contains(typeof(IPAddress)) ? objectToSerialize : objectToSerialize.ToString();
		}

		/// <inheritdoc />
		public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
		{
			if (!CanDeserialize(targetType, dataToDeserialize, context.Definition))
			{
				result = null;
				return false;
			}

			result = Deserialize(targetType, dataToDeserialize, context);
			return true;
		}

		/// <summary>
		/// Parses an IP address, surrounding whitespace ignored.
		/// IPv4 addresses are only accepted in their full dotted-decimal form, e.g. 192.168.0.1.
		/// The shorthand forms that IPAddress.TryParse also accepts are rejected, as they're rarely meant:
		/// fewer parts (1.2 is read as 1.0.0.2), hexadecimal parts, and leading zeros, which are read as octal (010.0.0.1 is read as 8.0.0.1).
		/// </summary>
		/// <param name="value">The text to parse.</param>
		/// <param name="result">The parsed address, or null when the text isn't a valid address.</param>
		/// <returns>True if the text is a valid address.</returns>
		internal static bool TryParseAddress(string value, out IPAddress result)
		{
			result = null;
			if (value == null)
			{
				return false;
			}

			value = value.Trim();
			if (!IPAddress.TryParse(value, out IPAddress address))
			{
				return false;
			}

			// The full form of an IPv4 address is the only one that is written back as the same text.
			if ((address.AddressFamily == AddressFamily.InterNetwork) && !string.Equals(address.ToString(), value, StringComparison.Ordinal))
			{
				return false;
			}

			result = address;
			return true;
		}

		/// <summary>
		/// Deserialize the data to a new instance of the target type, which this processor accepts.
		/// </summary>
		protected virtual object Deserialize(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			switch (dataToDeserialize)
			{
				case IPAddress _:
					return dataToDeserialize;
				case string valueStr:
					if (TryParseAddress(valueStr, out IPAddress value))
					{
						return value;
					}

					throw new SerializationException($"Failed to parse the string value '{valueStr}' to a value of type {nameof(IPAddress)}.");
				default:
					throw new SerializationException($"Failed to deserialize to a value of type {nameof(IPAddress)}.");
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return
				(objectToSerialize is IPAddress) &&
				(definition.SupportedTypes.Contains(typeof(IPAddress)) || definition.SupportedTypes.Contains(typeof(string)));
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			return
				(dataToDeserialize != null) &&
				typeof(IPAddress).IsAssignableFrom(targetType) &&
				(dataToDeserialize is IPAddress or string);
		}
	}
}
