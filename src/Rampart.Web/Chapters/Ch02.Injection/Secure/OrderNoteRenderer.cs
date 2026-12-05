using System.Text.Encodings.Web;
using Rampart.Web.Data;
using Microsoft.AspNetCore.Components;

namespace Rampart.Web.Chapters.Ch02.Secure;

// SECURE VERSION.
// Prepares the note shown by the staff page /orders/{number}.
public sealed class OrderNoteRenderer(DbConnectionFactory factory)
{
    #region book: xss-secure
    // Case 2.2. The note is encoded before entering the HTML: special characters such as
    // < and > become harmless, and any command stays visible text, not executed code.
    public async Task<MarkupString> RenderAsync(int orderId)
    {
        // STEP 1: read the note written by the customer from the database.
        string noteText = await Ch02Shared.OrderNoteAsync(factory, orderId);

        // STEP 2: encode the note. <img becomes &lt;img: the browser shows it
        // as text and does not run it.
        string safeNoteText = HtmlEncoder.Default.Encode(noteText);

        // STEP 3: build the HTML with the note already encoded.
        string html = $"<div class=\"note\">{safeNoteText}</div>";

        // STEP 4: now the HTML contains only harmless text, and it can be handed to Blazor as is.
        MarkupString markup = new MarkupString(html);
        return markup;
    }
    #endregion
}
