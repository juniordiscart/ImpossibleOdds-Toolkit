namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// Interface for deserialization processors that can apply data onto an existing instance.
	/// </summary>
	public interface IDeserializationToTargetProcessor : IDeserializationProcessor
	{
		/// <summary>
		/// Apply the data onto the existing target, if this processor handles it.
		/// </summary>
		/// <param name="deserializationTarget">The instance onto which the data is applied.</param>
		/// <param name="dataToDeserialize">The data to deserialize.</param>
		/// <param name="context">Context of the deserialization. Pass it on to the serializer to process nested values.</param>
		/// <returns>True if this processor handled the data, false if the next processor should be tried.</returns>
		bool TryDeserialize(object deserializationTarget, object dataToDeserialize, in SerializationContext context);
	}
}
