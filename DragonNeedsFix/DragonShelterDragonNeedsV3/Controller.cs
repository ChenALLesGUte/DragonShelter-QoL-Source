using UnityEngine;

namespace DragonShelterDragonNeedsV3;

public sealed class Controller : MonoBehaviour
{
	private void Awake()
	{
		Runtime.Ensure();
	}

	private void Update()
	{
		Runtime.Instance?.Tick();
	}
}
