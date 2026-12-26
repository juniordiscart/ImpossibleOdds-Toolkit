using System;

namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// Interface for deserialization processors.
	/// </summary>
	public interface IDeserializationProcessor : IProcessor
	{
		/// <summary>
		/// Deserialize the data to a new instance of the target type, if this processor handles it.
		/// </summary>
		/// <param name="targetType">The type of the instance to create.</param>
		/// <param name="dataToDeserialize">The data to deserialize.</param>
		/// <param name="context">Context of the deserialization. Pass it on to the serializer to process nested values.</param>
		/// <param name="result">The deserialized result, if the processor handles the data.</param>
		/// <returns>True if this processor handled the data, false if the next processor should be tried.</returns>
		bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result);
	}
}
