using System;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;

namespace ImpossibleOdds.Xml.Processors
{
	/// <summary>
	/// Processor for (de)serializing CDATA sections in an XML document. It uses a binary formatter in combination with formatting the binary result as a Base64 string.
	/// Note: the use of the BinaryFormatter is discouraged for safety purposes. However, there's no (built-in) alternative for transforming data to a stream of bytes.
	/// </summary>
	public class XmlCDataProcessor : ISerializationProcessor, IDeserializationProcessor
	{
		private readonly BinaryFormatter binaryFormatter;

		public XmlCDataProcessor()
		{
			binaryFormatter = new BinaryFormatter();
		}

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
			if (objectToSerialize is null or string)
			{
				return objectToSerialize;
			}

			byte[] binaryResult;
			if (objectToSerialize is byte[] bytes)
			{
				binaryResult = bytes;
			}
			else
			{
				using MemoryStream ms = new MemoryStream();
				lock (binaryFormatter)
				{
					binaryFormatter.Serialize(ms, objectToSerialize);
				}
				binaryResult = ms.ToArray();
			}

			return Convert.ToBase64String(binaryResult);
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
			// If the data is a string, then either assign it directly, or convert it to a binary string.
			if ((dataToDeserialize is string stringData))
			{
				if (typeof(string) == targetType)
				{
					return stringData;
				}

				try
				{
					dataToDeserialize = Convert.FromBase64String(stringData);
				}
				catch (FormatException e)
				{
					throw new XmlException($"The CDATA value is not valid Base64 text, and can't be transformed to a value of type {targetType.Name}.", e);
				}
			}

			// When the data is binary, then try to reconstruct it.
			if (dataToDeserialize is not byte[] binaryData)
			{
				throw new SerializationException($"The CDATA value could not be transformed to a valid instance of type {typeof(byte[]).Name} for further processing.");
			}

			if (typeof(byte[]) == targetType)
			{
				return binaryData;
			}

			object deserializedResult;
			using (MemoryStream ms = new MemoryStream(binaryData))
			{
				lock (binaryFormatter)
				{
					deserializedResult = binaryFormatter.Deserialize(ms);
				}
			}

			if (!targetType.IsInstanceOfType(deserializedResult))
			{
				throw new SerializationException($"The transformed result of type {deserializedResult.GetType().Name} could not be assigned to target type {targetType.Name}.");
			}

			return deserializedResult;

		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return true;
		}

		/// <summary>
		/// Does this processor accept the data to deserialize to the target type?
		/// </summary>
		public virtual bool CanDeserialize(Type targetType, object dataToDeserialize, ISerializationDefinition definition)
		{
			targetType.ThrowIfNull(nameof(targetType));
			definition.ThrowIfNull(nameof(definition));

			return
				((dataToDeserialize != null) || !SerializationUtilities.IsNullableType(targetType)) &&
				(dataToDeserialize is string or byte[]);
		}
	}
}