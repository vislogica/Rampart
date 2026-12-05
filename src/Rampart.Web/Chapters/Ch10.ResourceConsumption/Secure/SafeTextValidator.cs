using System.Text.RegularExpressions;

namespace Rampart.Web.Chapters.Ch10.Secure;

// SECURE VERSION (case 10.2).
// Validating a text with a regular expression can become extremely slow on certain specially
// crafted inputs (the problem is known as ReDoS). Here the expression is the same as the vulnerable
// version, ^(a+)+$, but protected by two defenses: a limit on the text length and a time
// limit for the match, beyond which it gives up instead of hanging.
// (Better still is to rewrite the expression as ^a+$: see chapter 10 of the book.)
public static class SafeTextValidator
{
    public const int MaxLength = 100;

    // How the validation ended: it also says which defense decided.
    public enum Outcome
    {
        Valid,      // the text matches
        Empty,      // empty text
        TooLong,    // rejected by the length limit, without using the regular expression
        NotValid,   // the regular expression was evaluated: the text does not match
        TimedOut,   // the match was interrupted by the time limit: text rejected
    }

    #region book: validation-secure
    // The same expression as the vulnerable version, but with a 100-millisecond timeout:
    // if the match takes longer, .NET interrupts it and throws RegexMatchTimeoutException.
    private static readonly Regex Pattern =
        new("^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(100));

    public static Outcome Check(string? input)
    {
        // STEP 1: an empty text is not valid.
        if (string.IsNullOrEmpty(input))
        {
            return Outcome.Empty;
        }

        // STEP 2: length limit. A text over 100 characters is rejected at once,
        // without even using the regular expression.
        bool isTooLong = input.Length > MaxLength;
        if (isTooLong)
        {
            return Outcome.TooLong;
        }

        // STEP 3: the text goes to the match, which however has a time limit.
        try
        {
            bool matches = Pattern.IsMatch(input);
            if (matches)
            {
                return Outcome.Valid;
            }
            return Outcome.NotValid;
        }
        catch (RegexMatchTimeoutException)
        {
            // STEP 4: after 100 ms .NET interrupted the match. The text is rejected: whoever
            // crafted it on purpose cannot keep the server busy.
            return Outcome.TimedOut;
        }
    }
    #endregion
}
