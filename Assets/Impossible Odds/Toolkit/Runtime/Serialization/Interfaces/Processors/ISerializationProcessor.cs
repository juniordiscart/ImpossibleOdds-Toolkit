namespace ImpossibleOdds.Serialization.Processors
{
	/// <summary>
	/// Interface for serialization processors.
	/// </summary>
	public interface ISerializationProcessor : IProcessor
	{
		/// <summary>
		/// Serialize the object to a data format supported by the serialization definition, if this processor handles it.
		/// </summary>
		/// <param name="objectToSerialize">The object to serialize.</param>
		/// <param name="context">Context of the serialization. Pass it on to the serializer to process nested values.</param>
		/// <param name="result">The serialized result, if the processor handles the object.</param>
		/// <returns>True if this processor handled the object, false if the next processor should be tried.</returns>
		bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result);
	}
}
