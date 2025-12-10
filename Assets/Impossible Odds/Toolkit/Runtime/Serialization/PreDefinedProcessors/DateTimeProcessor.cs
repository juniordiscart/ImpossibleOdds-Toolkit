namespace ImpossibleOdds.Serialization.Processors
{
	using System;
	using System.Globalization;

	/// <summary>
	/// A (de)serialization processor specifically to process DateTime values.
	/// </summary>
	public class DateTimeProcessor : ISerializationProcessor, IDeserializationProcessor
	{
		private readonly string dateTimeFormat = string.Empty;
		private readonly ISerializationDefinition definition = null;

		public ISerializationDefinition Definition
		{
			get => definition;
		}

		public DateTimeProcessor(ISerializationDefinition definition)
		: this(definition, string.Empty)
		{ }

		public DateTimeProcessor(ISerializationDefinition definition, string dateTimeFormat)
		{
			definition.ThrowIfNull(nameof(definition));
			this.definition = definition;
			this.dateTimeFormat = dateTimeFormat;
		}

		/// <summary>
		/// Attempt to serialize the object as a DateTime value.
		/// </summary>
		/// <param name="objectToSerialize">The object to serialize.</param>
		/// <param name="serializedResult">The serialized object.</param>
		/// <returns>True if the serialization is compatible and accepted, false otherwise.</returns>
		public bool Serialize(object objectToSerialize, out object serializedResult)
		{
			if ((objectToSerialize == null) || !SerializationUtilities.CanAssignTo(typeof(DateTime), objectToSerialize.GetType()))
			{
				serializedResult = null;
				return false;
			}

			if (Definition.SupportedTypes.Contains(typeof(DateTime)))
			{
				serializedResult = objectToSerialize;
				return true;
			}

			if (!Definition.SupportedTypes.Contains(typeof(string)))
			{
				throw new SerializationException("The converted type of a {0} type is not supported.", nameof(DateTime));
			}

			DateTime dtValue = (DateTime)objectToSerialize;
			string strValue = string.IsNullOrWhiteSpace(dateTimeFormat) ? dtValue.ToString(Definition.FormatProvider) : dtValue.ToString(dateTimeFormat);

			serializedResult = strValue;
			return true;
		}

		/// <summary>
		/// Attempt to deserialize the object to a DateTime value.
		/// </summary>
		/// <param name="targetType">The target type to deserialize the given data.</param>
		/// <param name="dataToDeserialize">The data deserialize and apply to the result.</param>
		/// <param name="deserializedResult">The result unto which the data is applied.</param>
		/// <returns>True if deserialization is compatible and accepted, false otherwise.</returns>
		public bool Deserialize(Type targetType, object dataToDeserialize, out object deserializedResult)
		{
			targetType.ThrowIfNull(nameof(targetType));

			if ((dataToDeserialize == null) || !SerializationUtilities.CanAssignTo(targetType, typeof(DateTime)))
			{
				deserializedResult = null;
				return false;
			}

			if (dataToDeserialize is DateTime)
			{
				deserializedResult = dataToDeserialize;
				return true;
			}

			// At this point, a conversion is needed, but all types other than string will throw an exception.
			if (dataToDeserialize is not string strValue)
			{
				throw new SerializationException("Only values of type {0} can be used to convert to a {1} value.", nameof(String), nameof(DateTime));
			}
			
			// If a format was specified, try to parse the string using that format first.
			if (!dateTimeFormat.IsNullOrWhiteSpace())
			{
				switch (dateTimeFormat)
				{
					case "o":
					case "O":
						if (DateTime.TryParse(strValue, Definition.FormatProvider, DateTimeStyles.RoundtripKind, out DateTime deserializedDateTime))
						{
							deserializedResult = deserializedDateTime;
							return true;
						}
						break;
					default:
						if (DateTime.TryParseExact(strValue, dateTimeFormat, Definition.FormatProvider, DateTimeStyles.None, out deserializedDateTime))
						{
							deserializedResult = deserializedDateTime;
							return true;
						}
						break;
				}
			}
			
			// Fallback to the default format provider.
			deserializedResult = DateTime.Parse(strValue, Definition.FormatProvider);
			return true;
		}
	}
}
