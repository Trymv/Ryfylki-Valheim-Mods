using System;
using System.Collections.Generic;
using System.Linq;

namespace RyfylkiQualityOfLife.Commands
{
    /// <summary>
    /// Texts for commands whose own help says too little. Those of the game are written after what the code of 1.0.32 reads,
    /// because its help leaves out parameters and names some that do nothing.
    /// </summary>
    internal static class KnownCommands
    {
        private const string OnOffText = "on or off. Switches when left out";
        private const string PlayerText = "Name, IP address or user ID of the player";
        private const string WorldKeyText = "Name of the key, with a value after it for some keys";
        private const string SearchText = "A part of the name";

        private static readonly Dictionary<string, CommandText> s_gameCommands = new Dictionary<string, CommandText>(StringComparer.OrdinalIgnoreCase)
        {
            ["help"] = new CommandText("Lists all commands.", May("part", "Which part of the list, from 1"), May("parts", "How many parts the list is cut in. 5 when left out")),
            ["lodbias"] = new CommandText("Shows or sets how far away details are drawn.", May("number", "Higher shows details further away")),
            ["fov"] = new CommandText("Shows or sets the field of view of the camera.", May("degrees", "More than 5")),
            ["kick"] = new CommandText("Throws a player out of the server.", Players("player", PlayerText)),
            ["ban"] = new CommandText("Keeps a player out of the server.", Players("player", PlayerText)),
            ["unban"] = new CommandText("Lets a banned player in again.", Need("player", "IP address or user ID of the player")),
            ["genloc"] = new CommandText("Makes all places of the world again, such as dungeons and ruins.", Choice("alt", "alt makes the special biomes instead", "alt")),
            ["players"] = new CommandText("Makes monsters as strong as for this number of players.", Need("number", "0 counts the real players again")),
            ["setkey"] = new CommandText("Sets a key of the world, such as a defeated boss.", Offered("key", WorldKeyText).AsRestOfLine()),
            ["removekey"] = new CommandText("Removes a key of the world.", Offered("key", WorldKeyText).AsRestOfLine()),
            ["resetkeys"] = new CommandText("Removes all keys of the world."),
            ["resetworldkeys"] = new CommandText("Sets all world modifiers back to normal."),
            ["setworldpreset"] = new CommandText("Sets all world modifiers to a ready-made choice.", Offered("preset", "Name of the choice")),
            ["setworldmodifier"] = new CommandText("Changes one world modifier.", Offered("modifier", "What to change"), new CommandParameter("value", "Not every value fits every modifier", source: ValueSource.ModifierValues)),
            ["setkeyplayer"] = new CommandText("Sets a key of your character.", Offered("key", WorldKeyText).AsRestOfLine()),
            ["removekeyplayer"] = new CommandText("Removes a key of your character.", Offered("key", WorldKeyText).AsRestOfLine()),
            ["listkeys"] = new CommandText("Lists the keys of the world and of your character."),
            ["sortcraft"] = new CommandText("Sorts the recipes at crafting stations.", Offered("order", "What to sort by")),
            ["debugmode"] = new CommandText("Turns debug mode on or off: Z flies, B builds for free, K kills enemies nearby and L removes loose items."),
            ["fly"] = new CommandText("Turns flying on or off.", May("speed", "How fast you fly, a whole number")),
            ["nocost"] = new CommandText("Turns building without materials on or off.", OnOff()),
            ["raiseskill"] = new CommandText("Raises a skill.", Offered("skill", "Name of the skill"), Need("amount", "How many levels, a whole number")),
            ["resetskill"] = new CommandText("Sets a skill back to 0.", Offered("skill", "Name of the skill")),
            ["yesiuseddevcommandsbutiwantmyachievementsanyway"] = new CommandText("Lets items and pieces made with cheats count for achievements.", Choice("choice", "1 turns the check for cheats off, 0 turns it on", "1", "0")),
            ["getstat"] = new CommandText("Shows one number from your statistics.", Offered("statistic", "Which number")),
            ["skiptime"] = new CommandText("Moves the time of the world forward.", May("seconds", "Seconds in the game. 240 when left out")),
            ["maxfps"] = new CommandText("Sets the most pictures per second.", Need("fps", "Pictures per second, a whole number")),
            ["timescale"] = new CommandText("Makes the game run faster or slower.", Need("speed", "1 is normal and 0.5 half as fast. 5 at most"), May("seconds", "How long the change takes. 0 when left out")),
            ["event"] = new CommandText("Starts a raid where you are.", Offered("raid", "Name of the raid")),
            ["printnetobj"] = new CommandText("Counts the objects around you by name.", May("radius", "In metres. 5 when left out")),
            ["find"] = new CommandText("Finds objects and places by name, and shows them on the map.", Offered("text", SearchText), May("pins", "How many to mark on the map. 1 when left out")),
            ["findtp"] = new CommandText("Takes you to an object or place with this name.", Offered("text", SearchText), May("number", "Which one in the list. The closest when left out"), May("distance", "Skips those closer than this, in metres. 30 when left out")),
            ["setfuel"] = new CommandText("Fills all fires and torches nearby.", May("amount", "How much fuel. 10 when left out")),
            ["ffsmooth"] = new CommandText("Sets how softly the free camera moves.", May("softness", "0 follows the mouse at once. Shows the number when left out")),
            ["location"] = new CommandText("Builds a place from the world in front of you. The world is NOT saved any more after this, unless you write SAVE.", Offered("place", "Name of the place"), Choice("SAVE", "Write SAVE, in capitals, to keep saving the world", "SAVE")),
            ["vegetation"] = new CommandText("Places a tree, bush, rock or other plant in front of you.", Offered("plant", "Name of the plant")),
            ["nextseed"] = new CommandText("Makes the next dungeon from this seed. The world is NOT saved any more after this.", Need("seed", "A whole number")),
            ["spawn"] = new CommandText(
                "Makes an item, monster or other object in front of you.",
                Offered("name", "Name of the object. With * at the end: everything that has this in its name"),
                May("amount", "How many. 1 when left out"),
                May("level", "Quality of an item, or 1 + stars of a monster. 1 when left out"),
                May("radius", "How far they are spread, in metres. 0.5 when left out"),
                Choice("p / e / i", "p picks the items up, e also equips them, i only if you do not have one", "p", "e", "i")),
            ["catch"] = new CommandText("Acts as if you caught a fish.", Offered("fish", "Name of the fish"), May("level", "Size of the fish. 1 when left out")),
            ["itemset"] = new CommandText(
                "Gives you a ready-made set of gear. Your things go to a gravestone and your skills to 0, unless you write keep.",
                Offered("set", "Name of the set"),
                May("quality", "Quality of the items, 4 at most. As in the set when left out"),
                Choice("keep", "Write keep to keep your things and skills", "keep")),
            ["recall"] = new CommandText("Brings the other players to you.", new CommandParameter("player", "A part of the name. Everybody when left out", true, ValueSource.Players)),
            ["goto"] = new CommandText("Takes you to a point of the map.", Need("x", "Metres east of the middle, a whole number"), Need("z", "Metres north of the middle, a whole number")),
            ["adrenaline"] = new CommandText("Sets your adrenaline.", May("amount", "100 when left out")),
            ["god"] = new CommandText("Nothing can hurt you.", OnOff()),
            ["ghost"] = new CommandText("Monsters do not see you.", OnOff()),
            ["nospawn"] = new CommandText("Stops new monsters from appearing by themselves.", OnOff()),
            ["beard"] = new CommandText("Changes your beard.", Offered("beard", "Name of the beard")),
            ["hair"] = new CommandText("Changes your hair.", Offered("hair", "Name of the hair")),
            ["model"] = new CommandText("Changes the body of your character.", Choice("body", "0 or 1", "0", "1")),
            ["tod"] = new CommandText("Locks the light of the day at a time.", Need("time", "0 and 1 are midnight, 0.5 is noon. -1 lets the time run again")),
            ["env"] = new CommandText("Locks the weather. resetenv brings the normal weather back.", Offered("weather", "Name of the weather").AsRestOfLine()),
            ["snow"] = new CommandText("Changes how much snow lies on the buildings nearby.", Need("amount", "From -1 to 1. Less than 0 takes snow away")),
            ["cinematic"] = new CommandText("Plays a film.", Offered("film", "Name of the film").AsRestOfLine()),
            ["cinematicsleep"] = new CommandText("Plays a film for everybody the next time you sleep.", Offered("film", "Name of the film").AsRestOfLine()),
            ["inventorysize"] = new CommandText("Shows or sets the rows of your inventory.", May("rows", "A whole number")),
            ["wind"] = new CommandText("Locks the wind. resetwind brings the normal wind back.", Need("direction", "In degrees"), Need("strength", "From 0 to 1")),
            ["resetwind"] = new CommandText("Brings the normal wind back."),
            ["filtercraft"] = new CommandText("Only shows recipes with this in the name. Without a name: shows all again.", May("name", SearchText).AsRestOfLine()),
            ["addstatus"] = new CommandText("Gives you an effect, such as Rested or Wet.", Offered("effect", "Name of the effect")),
            ["setpower"] = new CommandText("Gives you a boss power that is ready to use.", Offered("power", "Name of the power")),
            ["bind"] = new CommandText("Runs a command when you press a key. The key can also do something in the game.", Offered("key", "Name of the key, such as F8"), new CommandParameter("command", "The command with its parameters", source: ValueSource.Commands).AsRestOfLine()),
            ["unbind"] = new CommandText("Removes all commands from a key.", Offered("key", "Name of the key")),
            ["pevents"] = new CommandText("Shows, starts or stops the long events of the world.", new CommandParameter("action", "What to do", choices: new[] { "list", "start", "stop", "here" }), May("event", "Name of the event, for start and stop")),
            ["tombstone"] = new CommandText("Makes a gravestone where you are.", May("name", "The name on it. Yours when left out")),
            ["test"] = new CommandText("Sets a value that the makers of the game use for tests.", Need("key", "Name of the value"), May("value", "Removes the key when left out")),
            ["forcedelete"] = new CommandText("Deletes EVERYTHING around you, buildings too. Cannot be undone, so take a copy of the world first.", May("radius", "In metres. 5 when left out, and 150 at most"), May("name", "Only deletes things with this in the name")),
            ["respawntime"] = new CommandText("Sets how long it takes until you are back after death.", Need("seconds", "In seconds")),
            ["say"] = new CommandText("Writes in the chat.", Need("message", "Players near you see it").AsRestOfLine()),
            ["s"] = new CommandText("Shouts in the chat.", Need("message", "Everybody sees it").AsRestOfLine()),
            ["w"] = new CommandText("Whispers in the chat.", Need("message", "Only players very close to you see it").AsRestOfLine()),
            ["findbiome"] = new CommandText("Marks all biomes of a kind on the map.", Offered("biome", SearchText)),
            ["findbiometp"] = new CommandText("Takes you to the closest biome of a kind.", Offered("biome", SearchText)),
        };

        /// <summary>For commands of other mods: the parameters come from their help, and only the texts from here.</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> s_parameterTexts = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["ryfylki_raid"] = new Dictionary<string, string>
            {
                ["raid"] = "Name of the raid, or a part of it. Lists all raids when left out",
                ["seconds of warning"] = "From 0 to 3600. The raid comes at once when left out",
            },
            ["ryfylki_reset"] = new Dictionary<string, string>
            {
                ["upgrades | items | all"] = "upgrades: the town is level 1 again. items: empties its chests. all: both",
            },
        };

        public static CommandText Find(string command, string help, bool isFromGame)
        {
            if (isFromGame && s_gameCommands.TryGetValue(command, out CommandText known))
            {
                return known;
            }

            CommandText read = ParameterReader.Read(command, help);
            return s_parameterTexts.TryGetValue(command, out Dictionary<string, string> texts)
                ? new CommandText(read.Description, read.Parameters.Select(parameter => WithText(parameter, texts)).ToArray())
                : read;
        }

        private static CommandParameter WithText(CommandParameter parameter, Dictionary<string, string> texts)
        {
            return texts.TryGetValue(parameter.Name, out string text) ? parameter.Described(text) : parameter;
        }

        private static CommandParameter Need(string name, string description) => new CommandParameter(name, description);

        private static CommandParameter May(string name, string description) => new CommandParameter(name, description, true);

        private static CommandParameter Offered(string name, string description) => new CommandParameter(name, description, source: ValueSource.Command);

        private static CommandParameter Players(string name, string description) => new CommandParameter(name, description, source: ValueSource.Players);

        private static CommandParameter Choice(string name, string description, params string[] choices) => new CommandParameter(name, description, true, choices: choices);

        private static CommandParameter OnOff() => Choice("on / off", OnOffText, "on", "off");
    }
}
