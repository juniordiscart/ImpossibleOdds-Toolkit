using System;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// A (de)serialization processor specifically to process Guid values.
	/// </summary>
	public class GuidProcessor : ISerializationProcessor, IDeserializationProcessor
	{
		private string guidFormat = "D";
		
		/// <summary>
		/// The format to serialize Guid values.
		/// </summary>
		public string Format
		{
			get => guidFormat;
			set
			{
				switch (value)
				{
					case null:
					case "D":
					case "N":
					case "B":
					case "P":
					case "X":
						guidFormat = value;
						break;
					default:
						throw new ArgumentOutOfRangeException($"{nameof(Format)} is expected to be one of the following values: null, \"\", 'D', 'N', 'B', 'P' or 'X'.");
				}
			}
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
			return context.Definition.SupportedTypes.Contains(typeof(Guid)) ? objectToSerialize : ((Guid)objectToSerialize).ToString(Format);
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
				case Guid _:
					return dataToDeserialize;
				case string guidStr:
					try
					{
						return Guid.Parse(guidStr);
					}
					catch (Exception e)
					{
						throw new SerializationException($"Failed to parse the string value to a value of type {nameof(Guid)}.", e);
					}
				default:
					throw new SerializationException($"Failed to deserialize to a value of type {nameof(Decimal)}.");
			}
		}

		/// <summary>
		/// Does this processor accept the object to serialize?
		/// </summary>
		public virtual bool CanSerialize(object objectToSerialize, ISerializationDefinition definition)
		{
			definition.ThrowIfNull(nameof(definition));

			return
				(objectToSerialize is Guid) &&
				(definition.SupportedTypes.Contains(typeof(Guid)) || definition.SupportedTypes.Contains(typeof(string)));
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
				typeof(Guid).IsAssignableFrom(targetType) &&
				(dataToDeserialize is Guid or string);
		}
	}
}