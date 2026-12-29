namespace ImpossibleOdds.Serialization
{
    /// <summary>
    /// Implemented by serialization definitions to expose the lookup and sequence configurations they process objects with.
    /// Formats that read their data into intermediate structures, like JSON, use these to create the structures and to
    /// know which members an object defines, e.g. to only read the members it consumes.
    /// </summary>
    public interface ISerializationConfigurationProvider
    {
        /// <summary>
        /// The configuration for objects processed to and from a lookup data structure.
        /// </summary>
        ILookupSerializationConfiguration LookupConfiguration
        {
            get;
        }

        /// <summary>
        /// The configuration for objects processed to and from a sequence data structure.
        /// </summary>
        ISequenceSerializationConfiguration SequenceConfiguration
        {
            get;
        }
    }
}
