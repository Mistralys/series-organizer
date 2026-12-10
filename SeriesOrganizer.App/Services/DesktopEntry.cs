using System.Text;

namespace SeriesOrganizer.App.Services;

/// <summary>
/// Builds the text of a freedesktop.org Desktop Entry file. Pure string work, so it is testable on any OS. Follows the
/// Desktop Entry Specification's escaping rules: string values escape backslashes, and <c>Exec</c> arguments are
/// quoted with their own escapes and <c>%</c> doubled so a path is never read as a field code.
/// </summary>
public static class DesktopEntry
{
    /// <summary>Builds the entry; throws <see cref="ArgumentException"/> when a value contains a control character.</summary>
    public static string Build(string name, string executablePath, string workingDirectory, string iconPath, string wmClass)
    {
        var text = new StringBuilder();
        text.Append("[Desktop Entry]\n");
        text.Append("Type=Application\n");
        text.Append("Name=").Append(EscapeString(name)).Append('\n');
        text.Append("Exec=").Append(EscapeExec(executablePath)).Append('\n');
        text.Append("Path=").Append(EscapeString(workingDirectory)).Append('\n');
        text.Append("Icon=").Append(EscapeString(iconPath)).Append('\n');
        text.Append("Terminal=false\n");
        text.Append("Categories=AudioVideo;\n");
        text.Append("StartupWMClass=").Append(EscapeString(wmClass)).Append('\n');
        return text.ToString();
    }

    /// <summary>Escapes a plain string value: backslashes are doubled; control characters are rejected.</summary>
    public static string EscapeString(string value)
    {
        RejectControlCharacters(value);
        return value.Replace("\\", "\\\\", StringComparison.Ordinal);
    }

    /// <summary>
    /// Quotes a single <c>Exec</c> argument. Inside the double quotes <c>"</c>, <c>`</c>, <c>$</c> and <c>\</c> take a
    /// backslash, then the whole value goes through string escaping (which doubles each backslash again), and
    /// <c>%</c> becomes <c>%%</c>.
    /// </summary>
    public static string EscapeExec(string argument)
    {
        RejectControlCharacters(argument);

        var quoted = new StringBuilder("\"");
        foreach (var c in argument)
        {
            if (c is '"' or '`' or '$' or '\\')
            {
                quoted.Append('\\');
            }

            quoted.Append(c);
        }

        quoted.Append('"');
        return EscapeString(quoted.ToString()).Replace("%", "%%", StringComparison.Ordinal);
    }

    private static void RejectControlCharacters(string value)
    {
        if (value.Any(char.IsControl))
        {
            throw new ArgumentException("Desktop entry values must not contain control characters.", nameof(value));
        }
    }
}
