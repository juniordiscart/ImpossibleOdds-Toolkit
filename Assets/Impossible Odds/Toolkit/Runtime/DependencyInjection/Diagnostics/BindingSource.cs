using System.IO;

namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// The place in the source code where a binding was registered to a container.
	/// The values are filled in by the compiler at the call site, so recording them has no runtime cost.
	/// </summary>
#if UNITY_6000_5_OR_NEWER
	// Not reset when entering Play Mode without a domain reload: constant data, the same in every Play session.
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public readonly struct BindingSource
	{
		/// <summary>
		/// A source for bindings of which the registration site is not known.
		/// </summary>
		public static readonly BindingSource Unknown = new BindingSource(string.Empty, 0);

		/// <summary>
		/// The full path of the source file, as it was on the machine that compiled it.
		/// </summary>
		public string FilePath { get; }

		/// <summary>
		/// The line in the source file.
		/// </summary>
		public int LineNumber { get; }

		/// <summary>
		/// True when the registration site is known.
		/// </summary>
		public bool IsKnown => !string.IsNullOrEmpty(FilePath);

		/// <summary>
		/// The name of the source file, without its directory.
		/// </summary>
		public string FileName => IsKnown ? Path.GetFileName(FilePath) : string.Empty;

		public BindingSource(string filePath, int lineNumber)
		{
			FilePath = filePath ?? string.Empty;
			LineNumber = lineNumber;
		}

		public override string ToString()
		{
			return IsKnown ? $"{FileName}:{LineNumber}" : "unknown source";
		}
	}
}
