using System;
using ImpossibleOdds.Runnables;
using UnityEngine;
using UnityEngine.UIElements;

namespace ImpossibleOdds.Samples.ArenaDemo
{
	/// <summary>
	/// Access to the UI Toolkit tree that holds every panel of the game.
	/// Each panel is a child of the root, shown or hidden by the game flow states.
	///
	/// The tree can be replaced while playing: the panel renderer reloads it when ArenaDemo.uxml or
	/// ArenaDemo.uss changes. Everything that holds on to elements listens to onReloaded to find them again.
	/// </summary>
	public class UiRoot : IRunnable
	{
		public const string HiddenClass = "hidden";

		private const string RootName = "root";
		private const string ToastName = "toast";
		private const string ToastErrorClass = "toast--error";

		private VisualElement root = null;
		private int uiVersion = -1;
		private float toastTimeLeft = 0f;
		private Action onReady = null;

		/// <summary>
		/// Raised each time a new UI tree arrives, with all its panels hidden.
		/// Panels look up their elements again and hook up their buttons.
		/// </summary>
		public event Action<VisualElement> onReloaded;

		/// <summary>
		/// Whether the panel renderer has delivered its UI.
		/// </summary>
		public bool IsReady
		{
			get => root != null;
		}

		public VisualElement Root
		{
			get
			{
				if (root == null)
				{
					throw new InvalidOperationException("The UI isn't loaded yet. Use WhenReady to wait for it.");
				}

				return root;
			}
		}

		public UiRoot(PanelRenderer panelRenderer)
		{
			panelRenderer.ThrowIfNull(nameof(panelRenderer));

			// The panel renderer hands out its root element through this callback: right away when the UI
			// is already loaded, otherwise as soon as it is, and again each time the UI is reloaded.
			panelRenderer.RegisterUIReloadCallback(OnUIReloaded);
		}

		/// <summary>
		/// Invokes the action once the UI is loaded, or right away when it already is.
		/// </summary>
		public void WhenReady(Action action)
		{
			action.ThrowIfNull(nameof(action));

			if (IsReady)
			{
				action();
			}
			else
			{
				onReady += action;
			}
		}

		/// <summary>
		/// Finds a panel by name.
		/// </summary>
		public VisualElement GetPanel(string panelName)
		{
			VisualElement panel = Root.Q(panelName);
			if (panel == null)
			{
				throw new MissingReferenceException($"The UI has no panel named '{panelName}'.");
			}

			return panel;
		}

		/// <summary>
		/// Finds an element in a panel by name, and fails clearly when the UXML doesn't have it.
		/// </summary>
		public static T Find<T>(VisualElement parent, string name)
			where T : VisualElement
		{
			T element = parent.Q<T>(name);
			if (element == null)
			{
				throw new MissingReferenceException($"'{parent.name}' has no {typeof(T).Name} named '{name}'.");
			}

			return element;
		}

		public VisualElement ShowPanel(string panelName)
		{
			VisualElement panel = GetPanel(panelName);
			panel.RemoveFromClassList(HiddenClass);
			return panel;
		}

		public void HidePanel(string panelName)
		{
			GetPanel(panelName).AddToClassList(HiddenClass);
		}

		/// <summary>
		/// Shows a short message at the bottom of the screen.
		/// </summary>
		public void ShowToast(string message, bool isError = false, float duration = 3f)
		{
			Label toast = Find<Label>(Root, ToastName);
			toast.text = message;
			toast.EnableInClassList(ToastErrorClass, isError);
			toast.RemoveFromClassList(HiddenClass);
			toastTimeLeft = duration;
		}

		/// <summary>
		/// Whether a screen position, as Input.mousePosition gives it, is over a visible element that can be clicked.
		/// The player's gun uses it, so clicking a button doesn't also fire.
		/// </summary>
		public bool IsPointerOverUi(Vector2 screenPosition)
		{
			if ((root == null) || (root.panel == null))
			{
				return false;
			}

			// The Input Manager counts from the bottom of the screen, UI Toolkit from the top.
			Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
			VisualElement picked = root.panel.Pick(panelPosition);
			VisualElement container = root.Q(RootName);
			return (picked != null) && (picked != container) && container.Contains(picked);
		}

		private void OnUIReloaded(PanelRenderer panelRenderer, VisualElement rootElement, int version)
		{
			// The same version means the UI didn't change, e.g. when the component was re-enabled.
			if (version == uiVersion)
			{
				return;
			}

			uiVersion = version;
			root = rootElement;
			toastTimeLeft = 0f;

			// A fresh tree shows everything. Hide it all, and let the active state show its panel again.
			foreach (VisualElement child in root.Q(RootName).Children())
			{
				child.AddToClassList(HiddenClass);
			}

			onReloaded.InvokeIfNotNull(root);

			Action pending = onReady;
			onReady = null;
			pending.InvokeIfNotNull();
		}

		// Updated by the scene runner, so toasts also disappear while the game is paused.
		public void Update()
		{
			if ((toastTimeLeft <= 0f) || (root == null))
			{
				return;
			}

			toastTimeLeft -= Time.unscaledDeltaTime;
			if (toastTimeLeft <= 0f)
			{
				Find<Label>(Root, ToastName).AddToClassList(HiddenClass);
			}
		}
	}
}
