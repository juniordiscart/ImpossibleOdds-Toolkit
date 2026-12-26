namespace ImpossibleOdds.DependencyInjection
{
	/// <summary>
	/// Describes where an injected value came from: the container that holds the binding,
	/// the binding itself, and where in the source code that binding was registered.
	/// </summary>
	public readonly struct BindingOrigin
	{
		/// <summary>
		/// The container that holds the binding. For a composite container, this is the child container that supplied it.
		/// </summary>
		public IReadOnlyDependencyContainer Container { get; }

		/// <summary>
		/// The binding that supplied the value.
		/// </summary>
		public IDependencyBinding Binding { get; }

		/// <summary>
		/// Where the binding was registered.
		/// </summary>
		public BindingSource Source { get; }

		public BindingOrigin(IReadOnlyDependencyContainer container, IDependencyBinding binding, BindingSource source)
		{
			Container = container;
			Binding = binding;
			Source = source;
		}
	}
}
