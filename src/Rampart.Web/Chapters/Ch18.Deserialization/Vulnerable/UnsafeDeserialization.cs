using Newtonsoft.Json;

namespace Rampart.Web.Chapters.Ch18.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// It deserializes by reading the type from the data: that way the data decides which class to create,
// not the code. It is the way in for "insecure deserialization".
public static class UnsafeDeserialization
{
    #region book: deserialization-vulnerable
    // TypeNameHandling.All makes it read the type name from a "$type" field inside the data:
    // whoever sends the data chooses which type gets built.
    private static readonly JsonSerializerSettings UnsafeSettings = new()
    {
        TypeNameHandling = TypeNameHandling.All,
    };

    public static object? Read(string json)
    {
        // If the JSON contains "$type": "...DangerousType, Rampart.Web", the library creates exactly
        // that class and runs its constructor. Whoever wrote the JSON chooses the type.
        object? result = JsonConvert.DeserializeObject(json, UnsafeSettings);
        return result;
    }
    #endregion
}
