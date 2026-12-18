using System.Collections;
using NUnit.Framework;

namespace PupCms.Tests;

/// <summary>
/// Provides an NUnit-compatible replacement for xUnit's <c>Assert.Single</c>,
/// which asserts the collection has exactly one element and returns it.
/// </summary>
internal static class NunitHelpers
{
    public static T Single<T>(IEnumerable<T> collection)
    {
        var list = collection as ICollection<T> ?? collection.ToList();
        Assert.That(list.Count, Is.EqualTo(1));
        return list.First();
    }
}
