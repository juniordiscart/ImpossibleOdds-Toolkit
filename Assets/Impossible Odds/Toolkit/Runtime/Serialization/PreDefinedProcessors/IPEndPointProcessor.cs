using System;
using System.Net;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor specifically to process IP end point values, e.g. "192.168.0.1:8080" or "[::1]:8080".
	/// Values are serialized to their string representation, unless the serialization definition supports the type directly.
	/// </summary>
	public class IPEndPointProcessor : ISerializationProcessor, IDeserializationProcessor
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
			return context.Definition.SupportedTypes.Contains(typeof(IPEndPoint)) ? objectToSerialize : objectToSerialize.ToString();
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
		/// Deserialize the data to a new instance of the target type, which this processor accepts.
		/// </summary>
		protected virtual object Deserialize(Type targetType, object dataToDeserialize, in SerializationContext context)
		{
			switch (dataToDeserialize)
			{
				case IPEndPoint _:
					return dataToDeserialize;
				case string valueStr:
					if (TryParse(valueStr, out IPEndPoint value))
					{
						return value;
					}

					throw new SerializationException($"Failed to parse the string value '{valueStr}' to a value of type {nameof(IPEndPoint)}.");
				default:
					throw new SerializationException($"Failed to deserialize to a value of type {nameof(IPEndPoint)}.");
			}
		}

		/// <summary>
		/// Parses the string representation of an IP end point, as written by IPEndPoint.ToString():
		/// "address:port" for IPv4 addresses, and "[address]:port" for IPv6 addresses.
		/// </summary>
		private static bool TryParse(string value, out IPEndPoint result)
		{
			result = null;
			value = value.Trim();

			int portSeparator = value.LastIndexOf(':');
			if ((portSeparator <= 0) || (portSeparator == (value.Length - 1)))
			{
				return false;
			}

			string addressStr = value.Substring(0, portSeparator);
			string portStr = value.Substring(portSeparator + 1);

			// IPv6 addresses contain colons themselves, so they must be enclosed in brackets.
			if (addressStr.StartsWith("[") && addressStr.EndsWith("]"))
			{
				addressStr = addressStr.Substring(1, addressStr.Length - 2);
			}
			else if (addressStr.Contains(":"))
			{
				return false;
			}

			if (!IPAddressProcessor.TryParseAddress(addressStr, out IPAddress address) ||
				!int.TryParse(portStr, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int port) ||
				(port < IPEndPoint.MinPort) || (port > IPEndPoint.MaxPort))
			{
				return false;
			}

			result = new IPEndPoint(address, port);
			return true;
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return
				(objectToSerialize is IPEndPoint) &&
				(definition.SupportedTypes.Contains(typeof(IPEndPoint)) || definition.SupportedTypes.Contains(typeof(string)));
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
				typeof(IPEndPoint).IsAssignableFrom(targetType) &&
				(dataToDeserialize is IPEndPoint or string);
		}
	}
}
