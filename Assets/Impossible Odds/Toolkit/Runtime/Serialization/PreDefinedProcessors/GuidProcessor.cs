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
		/// The format to serialize Guid values: one of the standard Guid formats "D", "N", "B", "P" or "X", in upper or lower case.
		/// Null or empty uses the default format "D". Values are read in any of these formats, regardless of this setting.
		/// </summary>
		public string Format
		{
			get => guidFormat;
			set
			{
				// Empty is accepted as the default format, like Guid.ToString does.
				if (string.IsNullOrEmpty(value) || ((value.Length == 1) && ("DNBPX".IndexOf(char.ToUpperInvariant(value[0])) >= 0)))
				{
					guidFormat = value;
				}
				else
				{
					throw new ArgumentOutOfRangeException(nameof(value), value, $"{nameof(Format)} is expected to be null, empty, or one of the formats 'D', 'N', 'B', 'P' or 'X', in upper or lower case.");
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
					catch (FormatException e)
					{
						throw new SerializationException($"Failed to parse '{guidStr}' as a value of type {nameof(Guid)}.", e);
					}
				default:
					throw new SerializationException($"Failed to deserialize a value of type {dataToDeserialize?.GetType().Name ?? "null"} to a value of type {nameof(Guid)}.");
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