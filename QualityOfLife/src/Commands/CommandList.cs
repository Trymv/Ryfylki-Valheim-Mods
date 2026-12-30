using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>All commands the console knows. Mods add theirs to the same list, so they are here too.</summary>
    internal static class CommandList
    {
        private static readonly Dictionary<Terminal.ConsoleCommand, CommandText> s_texts = new Dictionary<Terminal.ConsoleCommand, CommandText>();
        private static readonly HashSet<string> s_failedCommands = new HashSet<string>();

        /// <summary>The commands that can be used now, and the cheats that only wait for "devcommands".</summary>
        public static IEnumerable<string> Names(Terminal terminal)
        {
            return GameAccess.Commands().Where(command => !command.Value.IsSecret && (command.Value.ShowCommand(terminal) || IsWaitingForCheats(command.Value, terminal))).Select(command => command.Key);
        }

        public static bool IsWaitingForCheats(string name, Terminal terminal) => TryFind(name, out Terminal.ConsoleCommand command) && IsWaitingForCheats(command, terminal);

        public static CommandText FindText(string name)
        {
            if (!TryFind(name, out Terminal.ConsoleCommand command))
            {
                return null;
            }

            if (!s_texts.TryGetValue(command, out CommandText text))
            {
                text = KnownCommands.Find(name, command.Description, IsFromGame(command));
                s_texts[command] = text;
            }

            return text;
        }

        /// <summary>What can be written for this parameter, or nothing when it is free.</summary>
        public static IEnumerable<string> FindValues(string name, CommandParameter parameter, Terminal terminal)
        {
            switch (parameter.Source)
            {
                case ValueSource.Command:
                    return FindOffered(name);
                case ValueSource.Choices:
                    return parameter.Choices;
                case ValueSource.Players:
                    return ZNet.instance == null ? Enumerable.Empty<string>() : ZNet.instance.GetPlayerList().Select(player => player.m_name);
                case ValueSource.Commands:
                    return Names(terminal);
                case ValueSource.ModifierValues:
                    return Enum.GetNames(typeof(WorldModifierOption));
                default:
                    return Enumerable.Empty<string>();
            }
        }

        private static List<string> FindOffered(string name)
        {
            // Many lists come from the world, and the game would keep an empty one until it is closed.
            if (ZNetScene.instance == null || s_failedCommands.Contains(name) || !TryFind(name, out Terminal.ConsoleCommand command))
            {
                return new List<string>();
            }

            try
            {
                return command.GetTabOptions() ?? new List<string>();
            }
            catch (Exception exception)
            {
                // This is code of the command, which can come from any mod.
                s_failedCommands.Add(name);
                QualityOfLifePlugin.Log.LogWarning($"The command {name} could not list its values: {exception.Message}");
                return new List<string>();
            }
        }

        private static bool TryFind(string name, out Terminal.ConsoleCommand command) => GameAccess.Commands().TryGetValue(name, out command);

        private static bool IsWaitingForCheats(Terminal.ConsoleCommand command, Terminal terminal)
        {
            return command.IsCheat && !terminal.IsCheatsEnabled() && ZNet.instance != null && ZNet.instance.IsServer();
        }

        /// <summary>A mod can replace a command of the game, and then the texts for the game's own are wrong.</summary>
        private static bool IsFromGame(Terminal.ConsoleCommand command)
        {
            Delegate action = (Delegate)GameAccess.CommandAction(command) ?? GameAccess.FailableCommandAction(command);
            return action != null && action.Method.DeclaringType?.Assembly == typeof(Terminal).Assembly;
        }
    }
}
