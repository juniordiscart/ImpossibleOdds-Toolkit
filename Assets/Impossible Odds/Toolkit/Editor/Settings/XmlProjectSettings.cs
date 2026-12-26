using System.Collections.Generic;

namespace ImpossibleOdds.Settings
{
	public class XmlProjectSettings : AbstractSingleSetting
	{
		private const string XmlUnityTypesAsAttributes = "IMPOSSIBLE_ODDS_XML_UNITY_TYPES_AS_ATTRIBUTES";

		public XmlProjectSettings(HashSet<string> loadedSymbols)
		: base(loadedSymbols)
		{ }

		public override string SettingName => "XML Serialization Settings";

		public override string Symbol => XmlUnityTypesAsAttributes;

		protected override string ToggleLabel => "Serialize Unity values using XML attributes.";

		protected override string GetDescription(bool isSet)
		{
			return isSet ?
				"Serialize Unity types by default using XML attributes:\n<position x=\"0\" y=\"2\" z=\"-10\" />" :
				"Serialize Unity types by default using XML elements:\n<position>\n  <x>0</x>\n  <y>2</y>\n  <z>-10</z>\n</position>";
		}
	}
}
