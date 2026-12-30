using BepInEx.Configuration;
using Ryfylki.Shared;
using UnityEngine;

namespace RyfylkiBuildables
{
    internal sealed class BuildableOptions
    {
        private const string Keys = "1. Keys";
        private const string Heights = "2. Heights and costs";
        private const string Climbing = "3. Climbing";
        private const string Air = "4. Building in the air";
        private const string Internal = "9. Internal";

        private const string LowerNumberWaits = "A lower number counts when the world is loaded again, and pieces that reach too far then fall.";

        private readonly ConfigFile _config;

        public BuildableOptions(ConfigFile config)
        {
            _config = config;
            MenuKey = config.Bind(Keys, "Scaffolding menu", KeyCode.LeftAlt, "Hold with a scaffolding in hand: build on top, remove the tower, or fill down to the ground.");
            ScaffoldCost = Number(Heights, "Wood for a scaffolding", 2, 0, 50, "For any height, and the wood for each metre comes in addition.");
            ScaffoldMetreCost = Decimal(Heights, "Wood for each metre of scaffolding", 1f, 0f, 20f, "In addition to the wood for any height. Rounded up for the whole scaffolding.");
            LadderCost = Decimal(Heights, "Wood for each metre of ladder", 1f, 0f, 20f, "Rounded up for the whole ladder.");
            HighestScaffold = Decimal(Heights, "Highest scaffolding", 6f, 2f, 10f, "In metres, for one scaffolding.");
            HighestLadder = Decimal(Heights, "Highest ladder", 10f, 2f, 20f, "In metres, for one ladder.");
            MostScaffolds = Number(Heights, "Most scaffoldings at once", 200, 10, 500, "For filling down and for removing a tower.");
            ScaffoldsInAir = Number(Air, "Scaffoldings in a row", 2, 1, 20, "How many hold outwards, end to end, with nothing below them. Fewer when they start from something weak. " + LowerNumberWaits);
            PlatformsInAir = Number(Air, "Hanging platforms in a row", 10, 1, 40, "How many can at least be built outwards with nothing below them. " + LowerNumberWaits);
            PassKey = config.Bind(Keys, "Go through a trapdoor", KeyCode.LeftControl, "Hold and press the use key to drop through a trapdoor, also without a ladder.");
            ClimbSpeed = Decimal(Climbing, "Climbing speed", 2.2f, 0.5f, 6f, "In metres each second.");
            FastClimbFactor = Decimal(Climbing, "Faster with the run key", 1.7f, 1f, 4f, "How many times faster you climb while you hold the run key.");
            StepDistance = Decimal(Climbing, "Step off distance", 1.1f, 0.3f, 2f, "How far above or below your feet a floor can be when you step off.");
            ScaffoldHeight = config.Bind(Internal, "Scaffolding height", 2f, new ConfigDescription("The last height you chose.", null, ServerSettings.OwnChoice));
            LadderHeight = config.Bind(Internal, "Ladder height", 2f, new ConfigDescription("The last height you chose.", null, ServerSettings.OwnChoice));
        }

        public ConfigEntry<KeyCode> MenuKey { get; }

        public ConfigEntry<KeyCode> PassKey { get; }

        public ConfigEntry<int> ScaffoldCost { get; }

        public ConfigEntry<float> ScaffoldMetreCost { get; }

        public ConfigEntry<int> ScaffoldsInAir { get; }

        public ConfigEntry<int> PlatformsInAir { get; }

        public ConfigEntry<float> LadderCost { get; }

        public ConfigEntry<float> HighestScaffold { get; }

        public ConfigEntry<float> HighestLadder { get; }

        public ConfigEntry<int> MostScaffolds { get; }

        public ConfigEntry<float> ClimbSpeed { get; }

        public ConfigEntry<float> FastClimbFactor { get; }

        public ConfigEntry<float> StepDistance { get; }

        public ConfigEntry<float> ScaffoldHeight { get; }

        public ConfigEntry<float> LadderHeight { get; }

        private ConfigEntry<int> Number(string section, string name, int value, int smallest, int largest, string description)
        {
            return _config.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<int>(smallest, largest)));
        }

        private ConfigEntry<float> Decimal(string section, string name, float value, float smallest, float largest, string description)
        {
            return _config.Bind(section, name, value, new ConfigDescription(description, new AcceptableValueRange<float>(smallest, largest)));
        }
    }
}
