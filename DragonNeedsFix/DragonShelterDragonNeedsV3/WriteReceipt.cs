using GenericServices.Foundation.GenericServices.Runtime.StatManagement;

namespace DragonShelterDragonNeedsV3;

internal sealed class WriteReceipt
{
	internal DragonOwner Owner;
	internal StatType Type;
	internal float Received;
	internal float Target;
	internal bool Refill;
}
