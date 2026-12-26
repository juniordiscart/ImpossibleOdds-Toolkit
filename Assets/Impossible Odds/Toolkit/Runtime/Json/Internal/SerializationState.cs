using System;
using System.IO;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Json
{
	internal struct SerializationState
	{
		public bool escapeSlashChar;
		public bool compactOutput;
		public TextWriter writer;

		/// <summary>
		/// The context of the (de)serialization, for the values that the serializer still has to break down.
		/// </summary>
		public SerializationContext context;

		/// <summary>
		/// The nesting depth of the arrays and objects being written. The state is passed by value, so each level has its own.
		/// </summary>
		public int depth;
		public int maxDepth;

		private int indentLvl;

		/// <summary>
		/// The current indentation level of the the writer.
		/// </summary>
		public int IndentationLevel
		{
			get => indentLvl;
			set => indentLvl = Math.Max(0, value);
		}

		public void ApplyOptions(JsonOptions options)
		{
			options.ThrowIfNull(nameof(options));
			escapeSlashChar = options.EscapeSlashCharacter;
			maxDepth = options.MaxDepth;
			compactOutput = options.CompactOutput;
		}

		public SerializationState Write(string value)
		{
			writer.Write(value);
			return this;
		}

		public SerializationState Write(char value)
		{
			writer.Write(value);
			return this;
		}

		/// <summary>
		/// Enters an array or object, and throws when that is nested deeper than the maximum depth.
		/// </summary>
		public void EnterNesting()
		{
			if (depth >= maxDepth)
			{
				throw new JsonException($"The data is nested deeper than the maximum depth of {maxDepth}.");
			}

			depth++;
		}

		public void NewLine()
		{
			if (!compactOutput)
			{
				writer.WriteLine();

				// Written one tab at a time, rather than as a string of tabs, which would be allocated for each nesting level.
				for (int i = 0; i < indentLvl; ++i)
				{
					writer.Write('\t');
				}
			}
		}

		public void AdvanceLine()
		{
			IndentationLevel += 1;
			NewLine();
		}

		public void ReturnLine()
		{
			IndentationLevel -= 1;
			NewLine();
		}
	}
}