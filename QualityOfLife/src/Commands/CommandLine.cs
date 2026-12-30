using System;
using System.Linq;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>The word that is being written in a line for the console.</summary>
    internal readonly struct CommandLine
    {
        private CommandLine(string text, int wordIndex, int start, int end)
        {
            Text = text;
            WordIndex = wordIndex;
            Start = start;
            End = end;
        }

        /// <summary>0 for the command itself, 1 for its first parameter. Counts like the game, where two spaces have an empty word between them.</summary>
        public int WordIndex { get; }

        public int Start { get; }

        public int End { get; }

        public string Text { get; }

        public string Word => Text.Substring(Start, End - Start);

        public string Command => Text.Split(' ')[0].ToLowerInvariant();

        public static CommandLine Read(string text, int caret)
        {
            int place = Math.Max(0, Math.Min(caret, text.Length));
            int start = place == 0 ? 0 : text.LastIndexOf(' ', place - 1) + 1;
            int nextSpace = text.IndexOf(' ', place);
            return new CommandLine(text, text.Take(place).Count(letter => letter == ' '), start, nextSpace < 0 ? text.Length : nextSpace);
        }

        /// <summary>Reads everything from this word on as one word.</summary>
        public CommandLine WithRestFrom(int wordIndex)
        {
            if (WordIndex < wordIndex)
            {
                return this;
            }

            int start = 0;
            for (int i = 0; i < wordIndex; i++)
            {
                start = Text.IndexOf(' ', start) + 1;
            }

            return new CommandLine(Text, wordIndex, start, Text.Length);
        }

        /// <returns>The line with the word replaced, and the place behind it.</returns>
        public (string Text, int Caret) Replace(string word, bool isMoreExpected)
        {
            string before = Text.Substring(0, Start) + word;
            string after = Text.Substring(End);
            string space = isMoreExpected && after.Length == 0 ? " " : string.Empty;
            return (before + space + after, before.Length + space.Length);
        }
    }
}
