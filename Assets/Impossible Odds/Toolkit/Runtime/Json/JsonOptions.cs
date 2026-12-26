using System;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Json
{
	public sealed class JsonOptions
	{
		/// <summary>
		/// The default maximum nesting depth of JSON arrays and objects.
		/// </summary>
		public const int DefaultMaxDepth = 256;

		private int maxDepth = DefaultMaxDepth;

		/// <summary>
		/// The maximum nesting depth of JSON arrays and objects, when reading and writing JSON text.
		/// Deeper data throws a JsonException, rather than overflowing the stack, which can't be caught and stops the application.
		/// </summary>
		/// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
		public int MaxDepth
		{
			get => maxDepth;
			set
			{
				if (value < 1)
				{
					throw new ArgumentOutOfRangeException(nameof(value), $"{nameof(MaxDepth)} is expected to be at least 1.");
				}

				maxDepth = value;
			}
		}

		/// <summary>
		/// Enable/disable whether the output should waste as little space as possible.
		/// </summary>
		public bool CompactOutput
		{
			get;
			set;
		} = true;

		/// <summary>
		/// Enable/disable escaping the '/' character in the output.
		/// </summary>
		public bool EscapeSlashCharacter
		{
			get;
			set;
		} = true;

		/// <summary>
		/// Serialization definition to alter the default behaviour of the JSON processor.
		/// </summary>
		public ISerializationDefinition SerializationDefinition
		{
			get;
			set;
		}

		/// <summary>
		/// Optional serialization configuration for lookup objects.
		/// </summary>
		public ILookupSerializationConfiguration LookupSerializationConfiguration
		{
			get;
			set;
		}

		/// <summary>
		/// Optional serialization configuration for sequence objects.
		/// </summary>
		public ISequenceSerializationConfiguration SequenceSerializationConfiguration
		{
			get;
			set;
		}
	}
}