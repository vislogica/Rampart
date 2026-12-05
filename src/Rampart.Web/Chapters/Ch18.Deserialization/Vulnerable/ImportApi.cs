namespace Rampart.Web.Chapters.Ch18.Vulnerable;

// VULNERABLE VERSION. The file imports of the Customers and Orders pages, read with the
// insecure methods. The line that matters lives in UnsafeXmlImport and UnsafeDeserialization.
public static class ImportApi
{
    // Case 18.1: "Import a customer from XML" on the Customers page.
    public static void MapXml(RouteGroupBuilder group)
    {
        group.MapPost("/import/xml", async (IFormFile file, Ch18Imports imports) =>
        {
            // STEP 1: read the received file.
            string xml = await Ch18Imports.ReadAsync(file);

            // STEP 2: interpret it with the permissive settings.
            string? name = UnsafeXmlImport.ReadCustomerName(xml);

            // STEP 3: the customer goes into the records with the name read from the file.
            return await imports.AddCustomerAsync(name);
        });
    }

    // Case 18.2: "Import an order from a file" on the Orders page.
    public static void MapJson(RouteGroupBuilder group)
    {
        group.MapPost("/import/json", async (IFormFile file) =>
        {
            // STEP 1: read the received file.
            string json = await Ch18Imports.ReadAsync(file);

            // STEP 2: interpret it, letting the data choose the type.
            object? result = UnsafeDeserialization.Read(json);

            // STEP 3: go back to the page saying which class was built.
            return Ch18Imports.ShowImported(result);
        });
    }
}
