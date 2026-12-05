using System.Text.Json.Serialization;

namespace Rampart.Web.Chapters.Ch08.Secure;

// The request and response classes (DTOs, Data Transfer Objects): they contain only the
// fields the client may see or send, not all the columns of the table.

#region book: profile-dto
// What the profile page shows.
public sealed record ProfileResponse(string DisplayName, string Email);

// What the user may change. An extra field in the JSON gets the request rejected (400).
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateProfileRequest(string DisplayName, string Email);
#endregion

#region book: order-line-dto
// The customer chooses only the product and the quantity. The price is not there: if the form
// sends it anyway, it is ignored.
public sealed record AddOrderLineRequest(int ProductId, int Quantity);
#endregion
