using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>
    /// Finds the parameters in the help text of a command. The game and most mods write them in brackets, such as
    /// "[name] [amount=1] - gives an item" or "Usage: give &lt;name&gt; [amount]".
    /// </summary>
    internal static class ParameterReader
    {
        private const string Group = @"(?:\[[^\[\]]+\]|<[^<>]+>)";
        private static readonly TimeSpan s_longestSearch = TimeSpan.FromMilliseconds(100);
        private static readonly Regex s_oneGroup = new Regex(Group, RegexOptions.None, s_longestSearch);

        public static CommandText Read(string command, string help)
        {
            string text = (help ?? string.Empty).Trim();
            try
            {
                return ReadGroups(command, text);
            }
            catch (RegexMatchTimeoutException)
            {
                return new CommandText(text);
            }
        }

        private static CommandText ReadGroups(string command, string text)
        {
            Match groups = FindGroups(command, text);
            if (!groups.Success)
            {
                return new CommandText(text);
            }

            string description = groups.Index == 0 ? text.Substring(groups.Length).TrimStart(' ', '-', ':', ',', '.') : text;
            CommandParameter[] parameters = s_oneGroup.Matches(groups.Value).Cast<Match>().Select((group, index) => ReadOne(group.Value, index)).ToArray();
            return new CommandText(description, parameters);
        }

        private static Match FindGroups(string command, string text)
        {
            string name = Regex.Escape(command);
            Match atStart = Regex.Match(text, $@"^(?:usage:?\s*)?(?:/?{name}\s+)?{Group}(?:\s*{Group})*", RegexOptions.IgnoreCase, s_longestSearch);
            return atStart.Success ? atStart : Regex.Match(text, $@"\b{name}\s+{Group}(?:\s*{Group})*", RegexOptions.IgnoreCase, s_longestSearch);
        }

        private static CommandParameter ReadOne(string group, int index)
        {
            string content = group.Substring(1, group.Length - 2).Trim();
            string[] choices = content.Split('|').Select(choice => choice.Trim()).Where(choice => choice.Length > 0).ToArray();
            if (choices.Length > 1)
            {
                return new CommandParameter(string.Join(" | ", choices), string.Empty, choices: choices);
            }

            ValueSource source = index == 0 ? ValueSource.Command : ValueSource.None;
            int equals = content.IndexOf('=');
            return equals <= 0
                ? new CommandParameter(content, string.Empty, source: source)
                : new CommandParameter(content.Substring(0, equals).Trim(), $"{content.Substring(equals + 1).Trim()} when left out", true, source);
        }
    }
}
