using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rampart.Web.Chapters.Ch18.Secure;

// SECURE VERSION (case 18.2).
// It deserializes into a fixed type, decided by the code: the received data cannot choose
// which class to create. System.Text.Json, with the default settings, does not read the type from the
// data, so it is not exposed to the problem.
public static class SafeDeserialization
{
    // What the client may send: only these fields, in this class and in no other.
    public sealed record ImportedOrder(string Reference, int Quantity);

    #region book: deserialization-secure
    private static readonly JsonSerializerOptions Options = new()
    {
        // An unexpected field makes the read fail, instead of going unnoticed.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static ImportedOrder? Read(string json)
    {
        // The target type is written here, in the code: ImportedOrder. A "$type"
        // in the data cannot change it.
        ImportedOrder? order = JsonSerializer.Deserialize<ImportedOrder>(json, Options);
        return order;
    }
    #endregion
}
