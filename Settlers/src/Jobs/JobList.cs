using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.People;

namespace RyfylkiSettlers.Jobs
{
    internal static class JobList
    {
        public static IJob Make(SettlerJob kind)
        {
            switch (kind)
            {
                case SettlerJob.Guard:
                    return new GuardJob();
                case SettlerJob.Forester:
                    return new ForesterJob();
                case SettlerJob.Miner:
                    return new MinerJob();
                case SettlerJob.Farmer:
                    return new FarmerJob();
                case SettlerJob.Cook:
                    return new CookJob();
                case SettlerJob.Gatherer:
                    return new GathererJob();
                case SettlerJob.Hunter:
                    return new HunterJob();
                case SettlerJob.Fisherman:
                    return new FishermanJob();
                case SettlerJob.Brewer:
                    return new BrewerJob();
                case SettlerJob.Thrall:
                    return new ThrallJob();
                default:
                    return new NoJob();
            }
        }

        /// <summary>What every working settler needs: a house and food.</summary>
        public static string CommonProblem(CommanderTable table, SettlerRecord settler) => HomeProblem(table, settler) ?? (FoodStore.IsHungry(settler) ? "Hungry, and there is no food" : null);

        public static string HomeProblem(CommanderTable table, SettlerRecord settler)
        {
            Bed bed = table.Objects.FindBed(settler.BedId);
            if (bed == null)
            {
                return "Needs a bed";
            }

            return Homes.IsHouse(bed) ? null : "The bed needs a roof above it";
        }

        public static string ChestProblem(CommanderTable table, SettlerRecord settler)
        {
            Container chest = table.Objects.FindChest(settler.ChestId);
            if (chest == null)
            {
                return settler.ChestId == 0L ? "Needs a chest" : "The chest is gone";
            }

            return ChestAccess.IsFull(chest) ? "The chest is full" : null;
        }
    }
}
