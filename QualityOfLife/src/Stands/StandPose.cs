using System.Linq;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>A way to stand. Some are the game's own for armour stands, others are made by this mod.</summary>
    internal sealed class StandPose
    {
        /// <summary>As in the game: weapons on the back and no moving arms.</summary>
        public const int Default = 0;

        /// <summary>The game's own is a dance step. This one is replaced by the kick of a player.</summary>
        public const int Kick = 10;
        public const int Ready = 100;
        public const int Guard = 101;
        public const int Planted = 102;
        public const int HeldUpright = 103;

        /// <summary>The game's pose that the last two are built on.</summary>
        public const int Upright = 2;

        private StandPose(int number, string name, bool needsBody = false)
        {
            NeedsBody = needsBody;
            Number = number;
            Name = name;
        }

        /// <summary>The numbers are those of the game's animator. A stand on a pole cannot sit.</summary>
        public static StandPose[] All { get; } =
        {
            new StandPose(Default, "Default"),
            new StandPose(HeldUpright, "Guard"),
            new StandPose(Planted, "Sword in ground"),
            new StandPose(Ready, "Ready to fight"),
            new StandPose(Guard, "Block or aim"),
            new StandPose(13, "Warrior"),
            new StandPose(Upright, "Upright"),
            new StandPose(1, "Arms out"),
            new StandPose(3, "Wave"),
            new StandPose(11, "Thumbs up"),
            new StandPose(12, "Roar"),
            new StandPose(Kick, "Kick"),
            new StandPose(7, "Hand at the belt"),
            new StandPose(6, "Hand at the back"),
            new StandPose(8, "Fasten the belt"),
            new StandPose(9, "Hold the mast"),
            new StandPose(4, "Smith"),
            new StandPose(5, "Cook"),
            new StandPose(14, "Sit", true)
        };

        public int Number { get; }

        public string Name { get; }

        /// <summary>Only for the male and female stand.</summary>
        public bool NeedsBody { get; }

        /// <summary>Whether this mod has to make the pose, instead of the game.</summary>
        public static bool IsOwn(int number) => number == Kick || number == Ready || number == Guard || number == Planted || number == HeldUpright;

        public static string NameOf(int number) => All.FirstOrDefault(pose => pose.Number == number)?.Name ?? "Other";
    }
}
