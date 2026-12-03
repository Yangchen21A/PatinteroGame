using System.Text;

/// <summary>
/// Week 13 (PT5): rules for player nicknames. Pure C# so it can be unit tested.
/// </summary>
public static class ProfileValidator
{
    public const int MinLength = 3;
    public const int MaxLength = 12;

    /// <summary>
    /// Trims and collapses spaces, then checks length and characters.
    /// Letters (including ñ and other accented letters), digits, space, '_' and '-' are allowed.
    /// </summary>
    public static bool TryValidateName(string raw, out string clean, out string error)
    {
        clean = "";
        if (raw == null) { error = "Please type a nickname."; return false; }

        var sb = new StringBuilder();
        bool lastWasSpace = false;
        foreach (char c in raw.Trim())
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace) sb.Append(' ');
                lastWasSpace = true;
                continue;
            }
            lastWasSpace = false;
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-'))
            {
                error = $"'{c}' is not allowed. Use letters, numbers, space, _ or -.";
                return false;
            }
            sb.Append(c);
        }

        clean = sb.ToString();
        if (clean.Length == 0) { error = "Please type a nickname."; return false; }
        if (clean.Length < MinLength) { error = $"Nickname must be at least {MinLength} characters."; return false; }
        if (clean.Length > MaxLength) { error = $"Nickname must be at most {MaxLength} characters."; return false; }

        error = null;
        return true;
    }
}
