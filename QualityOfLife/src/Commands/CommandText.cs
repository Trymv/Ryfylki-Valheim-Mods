using System.Collections.Generic;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>Where the suggestions for a parameter come from.</summary>
    internal enum ValueSource
    {
        None,

        /// <summary>What the command itself offers. The game only has this for the first parameter.</summary>
        Command,
        Choices,
        Players,
        Commands,
        ModifierValues,
    }

    /// <summary>One word that a command wants after its name.</summary>
    internal sealed class CommandParameter
    {
        public CommandParameter(string name, string description, bool isOptional = false, ValueSource source = ValueSource.None, params string[] choices)
        {
            Name = name;
            Description = description;
            IsOptional = isOptional;
            Source = choices.Length > 0 ? ValueSource.Choices : source;
            Choices = choices;
        }

        public string Name { get; }

        public string Description { get; }

        public bool IsOptional { get; }

        public ValueSource Source { get; }

        public string[] Choices { get; }

        /// <summary>The parameter is the rest of the line, spaces included.</summary>
        public bool IsRestOfLine { get; private set; }

        public CommandParameter AsRestOfLine()
        {
            IsRestOfLine = true;
            return this;
        }

        public CommandParameter Described(string description) => new CommandParameter(Name, description, IsOptional, Source, Choices) { IsRestOfLine = IsRestOfLine };
    }

    /// <summary>What a command does, and the parameters it takes.</summary>
    internal sealed class CommandText
    {
        public CommandText(string description, params CommandParameter[] parameters)
        {
            Description = description;
            Parameters = parameters;
        }

        public string Description { get; }

        public IReadOnlyList<CommandParameter> Parameters { get; }

        /// <param name="wordIndex">0 is the command itself.</param>
        public CommandParameter ParameterAt(int wordIndex) => wordIndex >= 1 && wordIndex <= Parameters.Count ? Parameters[wordIndex - 1] : null;
    }
}
