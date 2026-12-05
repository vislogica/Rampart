using Rampart.Web.Data;
using Microsoft.AspNetCore.Components;

namespace Rampart.Web.Chapters.Ch02.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Prepares the note shown by the staff page /orders/{number}.
public sealed class OrderNoteRenderer(DbConnectionFactory factory)
{
    #region book: xss-vulnerable
    // Case 2.2. The customer wrote the note in the portal, and it was saved in the database
    // as is. Here it is read back and put into the HTML without encoding: if it contains a command
    // for the browser, the browser of whoever opens the page runs it.
    public async Task<MarkupString> RenderAsync(int orderId)
    {
        // STEP 1: read the note written by the customer from the database.
        string noteText = await Ch02Shared.OrderNoteAsync(factory, orderId);

        // STEP 2: build the HTML by concatenating the note as is.
        // If noteText is  <img src=x onerror="alert('XSS')">  the command becomes part of the page.
        string html = $"<div class=\"note\">{noteText}</div>";

        // STEP 3: MarkupString tells Blazor "this is ready-made HTML, do not encode it".
        // The browser interprets it, and runs the command hidden in the note.
        MarkupString markup = new MarkupString(html);
        return markup;
    }
    #endregion
}
