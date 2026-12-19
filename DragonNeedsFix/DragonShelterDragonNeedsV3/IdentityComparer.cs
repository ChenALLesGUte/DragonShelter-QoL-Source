using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace DragonShelterDragonNeedsV3;

internal sealed class IdentityComparer<T> : IEqualityComparer<T> where T : class
{
	internal static readonly IdentityComparer<T> Instance = new IdentityComparer<T>();

	public bool Equals(T x, T y) => ReferenceEquals(x, y);

	public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
}
