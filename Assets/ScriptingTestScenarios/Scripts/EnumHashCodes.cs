using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds;
using UnityEngine;

public class EnumHashCodes : MonoBehaviour
{
	private enum EnumTypeA
	{
		[DisplayName(Name = "Enum Type A - A")]
		A,
		B
	}

	private enum EnumTypeB
	{
		[DisplayName(Name = "Enum Type B - A")]
		A,
		B
	}


	void Start()
	{
		Log.Info($"{EnumTypeA.A.DisplayName()} - {EnumTypeB.A.DisplayName()}");
	}
}
