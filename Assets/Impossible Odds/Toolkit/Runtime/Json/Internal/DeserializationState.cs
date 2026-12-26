using System.IO;
using System.Text;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Json
{
	internal struct DeserializationState
	{
		/// <summary>
		/// The context of the (de)serialization, of which the reader checks the cancellation token.
		/// </summary>
		public SerializationContext context;
		public ILookupSerializationConfiguration lookupConfiguration;
		public ISequenceSerializationConfiguration sequenceConfiguration;
		public TextReader reader;
		public StringBuilder buffer;

		/// <summary>
		/// The nesting depth of the arrays and objects being read. The state is passed by value, so each level has its own.
		/// </summary>
		public int depth;
		public int maxDepth;

		/// <summary>
		/// Is the reader done reading?
		/// </summary>
		public bool IsDone => reader.Peek() < 0;

		/// <summary>
		/// Peek at the next character to be read from the reader.
		/// </summary>
		public char Peek => (char)reader.Peek();

		/// <summary>
		/// Read a single character and advance the cursor in the reader.
		/// </summary>
		public char Read => (char)reader.Read();
	}
}