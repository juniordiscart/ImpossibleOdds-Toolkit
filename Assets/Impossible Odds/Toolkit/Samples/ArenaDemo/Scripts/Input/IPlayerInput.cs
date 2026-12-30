using UnityEngine;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// What the player wants the tank to do. The tank only depends on this interface, so another
	/// input method, e.g. touch controls or an AI, can be bound in the installer instead.
	/// See Docs/DependencyInjection.md#bindings.
	/// </summary>
	public interface IPlayerInput
	{
		/// <summary>
		/// Movement direction on the ground plane, with a length of at most 1.
		/// </summary>
		Vector3 Move
		{
			get;
		}

		/// <summary>
		/// Whether the player wants to fire.
		/// </summary>
		bool Fire
		{
			get;
		}

		/// <summary>
		/// The point on the ground the player aims at.
		/// </summary>
		bool TryGetAimPoint(out Vector3 point);
	}
}
