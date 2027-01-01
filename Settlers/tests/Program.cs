using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Logic;
using UnityEngine;

internal static class Program
{
    private static int s_failed;

    private static int Main()
    {
        TestSideMoves();
        TestAreaIsLimitedBySize();
        TestCornerAndSideAreChosenByLooking();
        TestAreaContains();
        TestDistanceToArea();
        TestSharesAreReached();
        TestMissingSeedsAreSkipped();
        TestSharesMakeRoom();
        TestLockedSharesStay();
        TestOldSharesBecomePercent();
        TestDayPlan();
        TestRest();
        TestSeedAverage();
        TestEfficiency();
        TestSwings();
        TestLevels();
        TestZones();
        TestPrices();
        TestAddingAShare();
        TestTimeUntilEvening();
        TestTrips();
        TestWeightedChoice();
        TestVeinLastsAsLongAsPlanned();
        TestRockHealth();
        TestVeinDice();
        TestAttackPlace();
        TestBackAttack();
        TestVisitedPlaces();
        TestDoorway();
        TestCompass();
        TestStoneFactor();
        TestDaylight();
        TestResearchTiers();
        TestTravel();
        TestProfessionCosts();
        TestHorn();
        TestSorting();
        TestStaminaAndCraftTime();
        TestPortals();
        TestTitles();
        TestRaids();
        TestWalkedWay();
        TestCallToArms();
        TestBell();
        TestMerchant();
        TestAim();
        TestWayCorner();
        TestDailyLuck();
        TestTax();
        TestDoors();
        TestSmith();
        TestLookingAt();
        TestFollowPlaces();
        TestStrikeSign();
        TestBallistaSupply();
        TestLadderChain();
        TestFloorMap();
        Console.WriteLine(s_failed == 0 ? "All tests passed" : $"{s_failed} checks failed");
        return s_failed;
    }

    private static void Check(bool isRight, string what)
    {
        if (!isRight)
        {
            s_failed++;
            Console.WriteLine($"FAILED: {what}");
        }
    }

    private static bool IsNear(Vector3 first, Vector3 second) => (first - second).magnitude < 0.01f;

    private static void TestStrikeSign()
    {
        Check(SignPicture.IsOnProhibition(new Vector2(0.5f, 0.5f)), "the line goes through the middle");
        Check(SignPicture.IsOnProhibition(new Vector2(0.7f, 0.7f)) && !SignPicture.IsOnProhibition(new Vector2(0.7f, 0.3f)), "the line rises to the right, as in the letter");
        Check(SignPicture.IsOnProhibition(new Vector2(0.11f, 0.5f)) && SignPicture.IsOnProhibition(new Vector2(0.5f, 0.89f)), "the ring goes all around");
        Check(!SignPicture.IsOnProhibition(new Vector2(0.95f, 0.95f)), "the line ends at the ring");
        Color icon = SignPicture.PixelAt(120, 72, 192, (across, up) => Color.blue);
        Check(icon.b > 0.9f && icon.r < 0.1f, "the picture is seen beside the line");
        Color hidden = SignPicture.PixelAt(96, 96, 192, (across, up) => Color.blue);
        Check(hidden.r > 0.5f && hidden.b < 0.2f, "the line is on top of the picture");
    }

    private static void TestFloorMap()
    {
        // A top of 4 x 4 m with a hole of 1 x 3 m from one side, as for a ladder.
        Vector3? Step(Vector3 from, Vector3 point)
        {
            bool isFloor = Mathf.Abs(point.x) <= 2f && Mathf.Abs(point.z) <= 2f;
            bool isHole = Mathf.Abs(point.x) < 0.5f && point.z < 1f;
            return isFloor && !isHole ? point : (Vector3?)null;
        }

        bool IsStraight(Vector3 from, Vector3 to) => System.Linq.Enumerable.Range(0, 21).All(i => Step(from, Vector3.Lerp(from, to, i / 20f)).HasValue);
        Vector3 start = new Vector3(-1f, 38f, -1f);
        Vector3 goal = new Vector3(1.2f, 38f, -1.2f);
        FloorMap map = new FloorMap(start, 9f, Step);
        System.Collections.Generic.List<Vector3> way = map.WayTo(goal);
        Check(way.Count > 0 && way[way.Count - 1] == goal && way.Exists(place => place.z >= 1f), "the way leads around the hole");
        System.Collections.Generic.List<Vector3> corners = FloorMap.Shorten(start, way, IsStraight);
        Check(corners.Count > 1 && corners.Count < way.Count && corners[corners.Count - 1] == goal, "only the corners are left");
        Check(!map.Contains(new Vector3(0f, 38f, 0f)) && map.WayTo(new Vector3(0f, 38f, 0f)).Count == 0, "nobody walks into the hole");
        Check(map.WayTo(new Vector3(1.2f, 35f, -1.2f)).Count == 0, "or to another floor");
        Check(new FloorMap(start, 9f, (from, point) => point).WayTo(new Vector3(20f, 38f, 0f)).Count == 0, "the map ends somewhere");
    }

    private static void TestLadderChain()
    {
        // The tower of a real town: three ladders with small landings.
        LadderEnds[] tower =
        {
            new LadderEnds(new Vector3(271.97f, 32.03f, -266.31f), new Vector3(270.55f, 34.03f, -267.73f)),
            new LadderEnds(new Vector3(269.85f, 34.03f, -267.73f), new Vector3(268.43f, 36.03f, -266.31f)),
            new LadderEnds(new Vector3(268.43f, 36.03f, -265.61f), new Vector3(269.85f, 38.03f, -264.19f)),
            new LadderEnds(new Vector3(300f, 32f, -300f), new Vector3(300f, 34f, -302f)),
        };
        Vector3 post = new Vector3(268.82f, 38.03f, -267.94f);
        Vector3 chest = new Vector3(270f, 32.13f, -242.54f);
        System.Collections.Generic.List<Vector3> down = LadderChain.Find(tower, post, chest, (top, place) => true);
        Check(down.Count == 6 && down[0] == tower[2].Top && down[5] == tower[0].Bottom, "all three ladders lead down, from the top one");
        System.Collections.Generic.List<Vector3> up = LadderChain.Find(tower, chest, post, (top, place) => true);
        Check(up.Count == 6 && up[0] == tower[0].Bottom && up[5] == tower[2].Top, "and the same ones up");
        System.Collections.Generic.List<Vector3> rest = LadderChain.Find(tower, new Vector3(268f, 36.03f, -266f), post, (top, place) => true);
        Check(rest.Count == 2 && rest[0] == tower[2].Bottom, "from a landing only the last ladder is left");
        System.Collections.Generic.List<Vector3> middle = LadderChain.Find(tower, new Vector3(271.2f, 33.2f, -267f), post, (top, place) => true);
        Check(middle.Count == 6 && middle[0] == tower[0].Bottom, "from the middle of the lowest ladder it still counts");
        Check(LadderChain.Find(tower, chest, chest + Vector3.up, (top, place) => true).Count == 0, "no ladder on the same floor");
        Check(LadderChain.Find(tower, chest, post, (top, place) => false).Count == 0, "no ladder of another tower");
        LadderEnds[] circle = { new LadderEnds(new Vector3(0f, 10f, 0f), new Vector3(0f, 10f, 1f)) };
        Check(LadderChain.Find(circle, new Vector3(0f, 10f, 0f), Vector3.zero, (top, place) => true).Count == 2, "it always ends");
    }

    private static void TestBallistaSupply()
    {
        Check(BallistaSupply.NeedsMissiles(0, 40) && BallistaSupply.NeedsMissiles(30, 40), "a ballista that is not nearly full is filled");
        Check(!BallistaSupply.NeedsMissiles(31, 40), "nobody walks for a few missiles");
        Check(!BallistaSupply.NeedsMissiles(0, 0), "a ballista that never runs out is left alone");
        Check(BallistaSupply.AmountToBring(10, 40, 100) == 30 && BallistaSupply.AmountToBring(10, 40, 7) == 7, "never more than there is room for, or than there is");
        Check(BallistaSupply.AmountToBring(50, 40, 100) == 0, "never less than nothing");
        string[] bestFirst = { "Flametal", "Metal", "Wood" };
        System.Collections.Generic.Dictionary<string, int> chest = new System.Collections.Generic.Dictionary<string, int> { ["Flametal"] = 0, ["Metal"] = 5, ["Wood"] = 80 };
        Check(BallistaSupply.ChooseKind(string.Empty, 0, bestFirst, kind => chest[kind]) == "Metal", "an empty ballista gets the best there is");
        Check(BallistaSupply.ChooseKind("Wood", 3, bestFirst, kind => chest[kind]) == "Wood", "a ballista keeps its kind");
        Check(BallistaSupply.ChooseKind("Flametal", 3, bestFirst, kind => chest[kind]) == null, "another kind does not fit");
        Check(BallistaSupply.ChooseKind("Flametal", 0, bestFirst, kind => chest[kind]) == "Metal", "what was in an empty ballista does not matter");
    }

    private static void TestSideMoves()
    {
        foreach (float yaw in new[] { 0f, 30f, 90f, 137f, 270f })
        {
            AreaEditor editor = new AreaEditor(new AreaRectangle(new Vector3(100f, 30f, -50f), 10f, 20f, yaw), new AreaLimits(1600f, 5f, 160f));
            Vector3 oppositeCorner = editor.Area.PointAt(0f, 0f);
            editor.ChooseSide(editor.Area.ToWorldDirection(new Vector3(1f, 0f, 0.2f)));
            editor.MoveSide(7);
            Check(Mathf.Approximately(editor.Area.Width, 17f) && Mathf.Approximately(editor.Area.Length, 20f), $"yaw {yaw}: only the chosen side moves");
            Check(IsNear(editor.Area.PointAt(0f, 0f), oppositeCorner), $"yaw {yaw}: the opposite corner stays");
        }
    }

    private static void TestAreaIsLimitedBySize()
    {
        AreaEditor editor = new AreaEditor(new AreaRectangle(Vector3.zero, 20f, 20f, 0f), new AreaLimits(1600f, 5f, 160f));
        editor.ChooseSide(Vector3.right);
        editor.MoveSide(500);
        Check(Mathf.Approximately(editor.Area.Width, 80f), "20 m wide can be 80 m long in 1600 square metres");
        Check(!editor.MoveSide(1), "it tells when it cannot grow");
        editor.MoveSide(-500);
        Check(Mathf.Approximately(editor.Area.Width, 5f), "never narrower than 5 m");
        editor.ChooseSide(Vector3.forward);
        editor.MoveSide(500);
        Check(Mathf.Approximately(editor.Area.Length, 160f), "never longer than 160 m");
    }

    private static void TestCornerAndSideAreChosenByLooking()
    {
        AreaEditor editor = new AreaEditor(new AreaRectangle(Vector3.zero, 20f, 20f, 0f), new AreaLimits(1600f, 5f, 160f));
        editor.ChooseCorner(new Vector3(-8f, 30f, 7f), new Vector3(10f, -2f, -9f));
        Check(editor.Corner == new Vector2Int(-1, 1), "the corner beside the player, also when looking at the opposite one");
        Check(editor.Side == new Vector2Int(-1, 0), "a new corner starts with the side in the direction of the look");
        editor.ChooseSide(new Vector3(-1f, 0f, 0.1f));
        Check(editor.Side == new Vector2Int(-1, 0), "the side in the direction of the look");
        editor.ChooseSide(new Vector3(0.1f, 0f, -1f));
        Check(editor.Side == new Vector2Int(0, 1), "looking back still chooses a side of the corner");
        editor.FollowLook(new Vector3(1f, 0f, 0.8f));
        Check(editor.Side == new Vector2Int(0, 1), "looking around a little keeps the side");
        editor.FollowLook(new Vector3(1f, 0f, 0.3f));
        Check(editor.Side == new Vector2Int(-1, 0), "looking clearly along the other side changes it");
    }

    private static void TestAreaContains()
    {
        AreaRectangle turned = new AreaRectangle(new Vector3(5f, 0f, 5f), 20f, 4f, 90f);
        Check(turned.Contains(new Vector3(5f, 99f, 14f)), "a turned area is long along z");
        Check(!turned.Contains(new Vector3(14f, 0f, 5f)), "a turned area is narrow along x");
        Check(turned.Contains(new Vector3(8f, 0f, 5f), 2f), "a margin makes it larger");
        Check(!default(AreaRectangle).Contains(Vector3.zero, 5f), "an empty area contains nothing");
    }

    private static void TestDistanceToArea()
    {
        AreaRectangle area = new AreaRectangle(Vector3.zero, 10f, 10f, 0f);
        Check(area.DistanceTo(new Vector3(2f, 50f, 2f)) == 0f, "no distance inside");
        Check(Mathf.Abs(area.DistanceTo(new Vector3(8f, 0f, 9f)) - 5f) < 0.001f, "distance to a corner");
    }

    private static void TestSharesAreReached()
    {
        Dictionary<string, int> wanted = new Dictionary<string, int> { ["birch"] = 20, ["beech"] = 80, ["oak"] = 0 };
        Dictionary<string, int> forest = new Dictionary<string, int>();
        for (int i = 0; i < 100; i++)
        {
            string next = SharedChoice.Next(wanted, forest, wanted.Keys);
            forest[next] = forest.TryGetValue(next, out int amount) ? amount + 1 : 1;
        }

        Check(forest["birch"] == 20 && forest["beech"] == 80 && !forest.ContainsKey("oak"), $"20 and 80 of 100: {string.Join(", ", forest)}");
    }

    private static void TestMissingSeedsAreSkipped()
    {
        Dictionary<string, int> wanted = new Dictionary<string, int> { ["birch"] = 20, ["beech"] = 80 };
        Dictionary<string, int> forest = new Dictionary<string, int>();
        Check(SharedChoice.Next(wanted, forest, new[] { "birch" }) == "birch", "birch when there are no beech seeds");
        Check(SharedChoice.Next(wanted, forest, new string[0]) == null, "nothing without seeds");
        Check(SharedChoice.Next(new Dictionary<string, int>(), forest, new[] { "birch" }) == null, "nothing when nothing is wanted");
    }

    private static void TestSharesMakeRoom()
    {
        Dictionary<string, int> shares = new Dictionary<string, int> { ["beech"] = 100, ["birch"] = 0, ["oak"] = 0 };
        shares = PercentShares.Change(shares, new string[0], "birch", 33);
        Check(shares["beech"] == 67 && shares["birch"] == 33, $"beech goes down to 67: {string.Join(", ", shares)}");
        shares = PercentShares.Change(shares, new string[0], "oak", 50);
        Check(shares.Values.Sum() == 100 && shares["oak"] == 50 && shares["beech"] > shares["birch"], $"the others keep their order: {string.Join(", ", shares)}");
        shares = PercentShares.Change(new Dictionary<string, int> { ["beech"] = 100 }, new string[0], "beech", 40);
        Check(shares["beech"] == 40 && PercentShares.FreePart(shares) == 60, "the only kind can go down");
    }

    private static void TestLockedSharesStay()
    {
        Dictionary<string, int> shares = new Dictionary<string, int> { ["beech"] = 60, ["birch"] = 30, ["oak"] = 10 };
        string[] locked = { "oak" };
        shares = PercentShares.Change(shares, locked, "beech", 100);
        Check(shares["oak"] == 10 && shares["beech"] == 90 && shares["birch"] == 0, $"only 90 % is left beside a locked oak: {string.Join(", ", shares)}");
        Check(PercentShares.LargestFor(shares, locked, "birch") == 90, "at most 90 % for the others");
    }

    private static void TestOldSharesBecomePercent()
    {
        Dictionary<string, int> shares = PercentShares.Normalized(new Dictionary<string, int> { ["beech"] = 100, ["birch"] = 50 });
        Check(shares["beech"] == 67 && shares["birch"] == 33, $"100 and 50 become 67 and 33: {string.Join(", ", shares)}");
    }

    private static void TestDayPlan()
    {
        Check(DayPlan.At(13.6f / 24f) == DayPart.Work, "work in the day");
        Check(DayPlan.At(19f / 24f) == DayPart.Evening, "awake at home in the evening");
        Check(DayPlan.At(23f / 24f) == DayPart.Sleep && DayPlan.At(3f / 24f) == DayPart.Sleep, "asleep at night");
    }

    private static void TestRest()
    {
        Check(WorkMath.RestSeconds(120f, 1.5f) < WorkMath.RestSeconds(120f, 0.5f), "efficient settlers rest less");
    }

    private static void TestSeedAverage()
    {
        const int rolls = 1000;
        float total = Enumerable.Range(0, rolls).Sum(i => WorkMath.WholeAmount(1.2f, (i + 0.5f) / rolls));
        Check(Mathf.Abs(total / rolls - 1.2f) < 0.002f, $"1.2 seeds on average, was {total / rolls}");
    }

    private static void TestEfficiency()
    {
        Check(WorkMath.Efficiency(0f, 1, 0.03f) < WorkMath.Efficiency(20f, 1, 0.03f), "hungry is slower than any food");
        Check(WorkMath.Efficiency(20f, 1, 0.03f) < WorkMath.Efficiency(100f, 1, 0.03f), "better food is faster");
        Check(WorkMath.Efficiency(50f, 1, 0.03f) < WorkMath.Efficiency(50f, 10, 0.03f), "comfort is faster");
    }

    private static void TestSwings()
    {
        Check(WorkMath.SwingsNeeded(new[] { 1000f }, 0f) == 80, "never more than 80 swings");
        Check(WorkMath.SwingsNeeded(new[] { 10f }, 500f) == 3, "never less than 3 swings");
        Check(WorkMath.SwingsNeeded(new[] { 80f, 60f, 60f, 60f }, 40f) == 12, "a beech with a bronze axe: 3 for the tree, 3 for the trunk and 3 for each half");
        Check(WorkMath.SwingsNeeded(new[] { 80f, 60f, 60f, 60f }, 15f) == 26, "a stone axe needs more");
    }

    private static void TestStaminaAndCraftTime()
    {
        Check(WorkMath.StaminaOf(0) == 100f && WorkMath.StaminaOf(5) == 225f, "25 more stamina for each rank");
        Check(Math.Abs(WorkMath.StaminaRegain(0) - 5f) < 0.001f && Math.Abs(WorkMath.StaminaRegain(3) - 6.5f) < 0.001f, "10 % faster for each rank");
        Check(WorkMath.CraftTime(0, 0.1f) == 1f && WorkMath.CraftTime(3, 0.1f) < WorkMath.CraftTime(2, 0.1f) && WorkMath.CraftTime(50, 0.1f) > 0f, "cooks get faster, but never need no time");
        Check(UpgradeCosts.GuardBows.SequenceEqual(new[] { ("Coins", 25) }), "bows cost 25 coins");
        Check(UpgradeCosts.Scout.OrderBy(part => part.Item1).SequenceEqual(new[] { ("Bronze", 100), ("Coins", 250), ("TrollHide", 50) }), "the price of the scout");
        Check(Enumerable.Range(1, UpgradeCosts.HighestStamina).All(rank => UpgradeCosts.ForStamina(rank).Count == 2), "each rank of stamina costs something");
        Check(UpgradeCosts.Healer.SequenceEqual(new[] { ("Coins", 2500), ("Cloudberry", 500), ("LoxPie", 50) }), "the price of the healer");
    }

    private static void TestCallToArms()
    {
        Check(UpgradeCosts.CallToArms.OrderBy(part => part.Item1).SequenceEqual(new[] { ("Coins", 250), ("Silver", 20) }), "the price of the call to arms");
        Check(UpgradeCosts.BruteTactics.SequenceEqual(new[] { ("TrophyGoblinBrute", 3), ("BlackMetal", 20) }), "the price of the tactics");
        Check(ArmsRules.SecondsLeft(ArmsRules.Never, 5000d) == 0d && ArmsRules.SecondsUntilReady(ArmsRules.Never, 5000d) == 0d, "a town that never called can call");
        Check(ArmsRules.SecondsLeft(1000d, 1000d) == 180d && ArmsRules.SecondsLeft(1000d, 1180d) == 0d, "a call works for three minutes");
        Check(ArmsRules.SecondsUntilReady(1000d, 1180d) == 300d && ArmsRules.SecondsUntilReady(1000d, 1480d) == 0d, "and the next one is possible five minutes after its end");
        Check(ArmsRules.SecondsUntilReady(9000d, 1000d) == 0d, "a world whose time was set back is not locked");
        Check(ArmsRules.Describe(125d) == "2:05" && ArmsRules.Describe(59.5d) == "1:00", "time in minutes and seconds");
    }

    private static void TestPortals()
    {
        Check(PortalTiers.RankFor("Bronze") == 1 && PortalTiers.RankFor("TinOre") == 1 && PortalTiers.RankFor("IronScrap") == 2, "metals of a biome belong to its rank");
        Check(PortalTiers.RankFor("Wood") == 0, "normal things have no rank");
        Check(PortalTiers.At(1).Cost.SequenceEqual(new[] { ("TrophyTheElder", 1), ("Bronze", 25) }), "the first rank costs the trophy and 25 bronze");
    }

    private static void TestTitles()
    {
        string[] titles = Enumerable.Range(1, 5).Select(Titles.For).ToArray();
        Check(titles.SequenceEqual(new[] { "Bóndi", "Bóndi", "Jarl", "Jarl", "Konungr" }), "the title rises with the town");
    }

    private static void TestWalkedWay()
    {
        WalkedWay way = new WalkedWay(new[] { Vector3.zero, new Vector3(0f, 0f, 10f), new Vector3(0.1f, 0f, 10f), new Vector3(10f, 5f, 10f) });
        Check(Mathf.Approximately(way.Length, 20f) && way.Points.Count == 3, "the height does not count, and points at the same place are one");
        Check(IsNear(way.PointAt(4f), new Vector3(0f, 0f, 4f)) && IsNear(way.PointAt(15f), new Vector3(5f, 2.5f, 10f)), "places on the way");
        Check(IsNear(way.PointAt(-2f), new Vector3(0f, 0f, -2f)) && IsNear(way.PointAt(22f), new Vector3(12f, 5f, 10f)), "straight on before the start and after the end");
        Check(IsNear(way.FirstDirection, new Vector3(0f, 0f, 1f)) && IsNear(way.LastDirection, new Vector3(1f, 0f, 0f)), "directions at both ends");
        Check(new WalkedWay(new Vector3[0]).IsEmpty && new WalkedWay(new[] { Vector3.zero, Vector3.zero }).IsEmpty && new WalkedWay(new Vector3[0]).Length == 0f, "ways that lead nowhere");
    }

    private static void TestRaids()
    {
        Check(RaidRules.SizeAt(1) == 1f && RaidRules.SizeAt(5) == 2f, "twice as large at the highest level");
        Check(RaidRules.StartAfterDeath(100f, 50f) == 350f && RaidRules.StartAfterDeath(1000f, 50f) == 1000f, "five minutes of peace after a death");
        foreach (float yaw in new[] { 0f, 30f, 135f, 290f })
        {
            AreaRectangle town = new AreaRectangle(new Vector3(100f, 30f, -50f), 40f, 80f, yaw);
            for (float share = 0.02f; share < 1f; share += 0.05f)
            {
                Vector3 gate = RaidRules.PointOnBorder(town, share);
                Vector3 direction = RaidRules.DirectionOut(town, gate);
                Check(Math.Abs(direction.magnitude - 1f) < 0.001f && !town.Contains(gate + direction * 1f) && town.Contains(gate - direction * 1f, 0.1f), $"the way out at {share:0.00} with yaw {yaw}");
            }
        }
    }

    private static void TestBell()
    {
        float[] samples = BellTone.Make(620f, 3f, 22050);
        Check(samples.All(sample => Math.Abs(sample) <= 1f) && samples.Take(4000).Max() > 0.2f, "the bell can be heard and is not cut off");
        Check(Math.Abs(samples[samples.Length - 1]) < 0.01f, "the bell ends softly");
    }

    private static void TestMerchant()
    {
        Check(MerchantGoods.All.Select(ware => ware.Item).Distinct().Count() == MerchantGoods.All.Count, "each ware once");
        Check(MerchantGoods.All.All(ware => ware.Payment < ware.Price || ware.Price == 1), "nobody earns by buying and selling the same");
        Check(Enumerable.Range(1, 8).All(level => MerchantGoods.All.Count(ware => ware.Level == level && ware.IsRare) is 1 or 2), "one or two rare wares for each biome");
        int rare = 0;
        for (int seed = 1; seed <= 500; seed++)
        {
            List<Ware> offers = MerchantGoods.Offers(seed, 8);
            List<Ware> wishes = MerchantGoods.Wishes(seed, 8);
            Check(!offers.Select(ware => ware.Item).Intersect(wishes.Select(ware => ware.Item)).Any(), "never sells and wants the same");
            Check(MerchantGoods.Offers(seed, 3).All(ware => ware.Level <= 3) && MerchantGoods.Offers(seed, 3).SequenceEqual(offers.Where(ware => ware.Level <= 3)), "more biomes do not change the others");
            rare += offers.Count(ware => ware.IsRare);
        }

        Check(rare > 900 && rare < 1500, $"about 2.4 rare offers with all biomes, but {rare} in 500 visits");
    }

    private static void TestPrices()
    {
        int[] settlers = { 0, 4, 5, 9, 10, 14, 15 };
        int[] prices = { 50, 50, 100, 100, 150, 150, 200 };
        Check(settlers.Select(count => Prices.NextSettler(50, count)).SequenceEqual(prices), "50 more for every five settlers");
    }

    private static void TestLevels()
    {
        Check(CityLevels.At(1).MostSettlers == 5 && CityLevels.At(1).Cost.Count == 0, "five settlers on the first level");
        for (int level = 2; level <= CityLevels.Highest; level++)
        {
            Check(CityLevels.At(level).MostSettlers > CityLevels.At(level - 1).MostSettlers && CityLevels.At(level).LargestSize > CityLevels.At(level - 1).LargestSize, $"level {level} is better");
            Check(CityLevels.At(level).Cost.Count > 0, $"level {level} costs something");
        }

        CityLevel grown = CityLevels.At(5).With(true, true);
        Check(grown.LargestSize == 20000f && grown.MostSettlers == 25 && grown.Cost.Count == CityLevels.At(5).Cost.Count, "twice the area and five more settlers");
        Check(CityLevels.At(5).With(false, false).LargestSize == 10000f && CityLevels.At(5).With(false, false).MostSettlers == 20, "nothing more without the upgrades");
        Check(UpgradeCosts.Landnam.Contains(("Stone", 2000)) && UpgradeCosts.Veizla.Contains(("RoastedCrustPie", 50)), "the costs of the user");
    }

    private static void TestZones()
    {
        Check(ZoneMath.ZoneAt(new Vector3(31f, 0f, -33f)) == (0, -1) && ZoneMath.ZoneAt(new Vector3(33f, 0f, 0f)) == (1, 0), "squares have their middle at 0");
        AreaRectangle town = new AreaRectangle(new Vector3(297f, 32f, -248f), 160f, 125f, 45f);
        Vector3 table = town.PointAt(0.05f, 0.05f);
        List<(int X, int Y)> zones = ZoneMath.ZonesOf(town, table);
        Check(town.Corners().All(corner => zones.Contains(ZoneMath.ZoneAt(corner))), "all corners are loaded");
        Check(Enumerable.Range(0, 1000).All(i => zones.Contains(ZoneMath.ZoneAt(town.PointAt(i % 40 / 39f, i / 40 / 24f)))), "no hole in the town");
        (int X, int Y) middle = ZoneMath.ZoneAt(table);
        Check(zones.Contains((middle.X - 1, middle.Y - 1)) && zones.Contains((middle.X + 1, middle.Y + 1)), "the squares around the table");
        Check(zones.Count == zones.Distinct().Count() && zones.Count < 40, $"not too many squares: {zones.Count}");
        Check(town.Corners().All(corner => ZoneMath.IsNear(town, ZoneMath.ZoneAt(corner).X, ZoneMath.ZoneAt(corner).Y)), "near everywhere in the town");
        for (int degrees = 0; degrees < 360; degrees += 5)
        {
            Vector3 way = new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad));
            float distance = 0f;
            while (town.DistanceTo(town.Center + way * distance) < 49f)
            {
                distance += 1f;
            }

            (int X, int Y) zone = ZoneMath.ZoneAt(town.Center + way * distance);
            Check(ZoneMath.IsNear(town, zone.X, zone.Y), $"near at 50 m, {degrees} degrees");
        }

        Check(!ZoneMath.IsNear(town, 20, 20) && !ZoneMath.IsNear(default, 0, 0), "not far away, and not without an area");
    }

    private static void TestAddingAShare()
    {
        Dictionary<string, int> one = PercentShares.Change(new Dictionary<string, int>(), new HashSet<string>(), "Raspberry", 100);
        Check(one["Raspberry"] == 100, "the first kind gets everything");
        Dictionary<string, int> two = PercentShares.Change(one, new HashSet<string>(), "Blueberry", 50);
        Check(two["Raspberry"] == 50 && two["Blueberry"] == 50, "the second kind gets half");
        Dictionary<string, int> locked = PercentShares.Change(one, new HashSet<string> { "Raspberry" }, "Blueberry", 50);
        Check(locked["Raspberry"] == 100 && locked["Blueberry"] == 0, "a locked kind gives nothing away");
    }

    private static void TestTimeUntilEvening()
    {
        const double day = 1800d;
        Check(Mathf.Approximately(TripPlan.SecondsUntilEvening(day * 5d + 270d, day), 1260f), "21 minutes from 6:00 to 18:00");
        Check(TripPlan.SecondsUntilEvening(day * 0.9d, day) <= 0f, "nothing left at night");
    }

    private static void TestTrips()
    {
        for (float left = 0f; left <= 1300f; left += 10f)
        {
            TripTimes around = TripPlan.Around(left, 300f);
            TripTimes mine = TripPlan.ToMine(left, 0.7f);
            Check(!around.IsPossible || around.AwaySeconds < left, $"back before the evening with {left} s left");
            Check(!mine.IsPossible || mine.AwaySeconds < left, $"back from the mine with {left} s left");
        }

        Check(Mathf.Approximately(TripPlan.Around(1260f, 300f).AwaySeconds, 300f), "a trip has the wanted length");
        Check(Mathf.Approximately(TripPlan.ForDay(1260f).AwaySeconds, 1200f), "away all day, and back one minute before 18:00");
        Check(!TripPlan.ForDay(120f).IsPossible, "too late to leave for the day");
        Check(!TripPlan.Around(100f, 300f).IsPossible, "too late for a trip");
        Check(Mathf.Approximately(TripPlan.ToMine(1260f, 0.5f).WorkSeconds, TripPlan.ForDay(1260f).WorkSeconds * 0.5f), "half the work when the way takes half the day");
        Check(TripPlan.ToMine(1260f, TravelTiers.ShareOfDay(8, 20000f)).IsPossible, "even the other end of the map gives a little");
    }

    private static void TestTravel()
    {
        int best = TravelTiers.Highest;
        Check(best == ResearchTiers.Highest, "one way to travel for each boss");
        Check(Mathf.Approximately(TravelTiers.ShareOfDay(best, 5000f), 0.75f) && Mathf.Approximately(TravelTiers.ShareOfDay(best, 10000f), 0.5f), "the best way loses 25 % at 5000 m and 50 % at 10000 m");
        Check(TravelTiers.For(1500f).Level == 0 && TravelTiers.For(1501f).Name == "Raft", "the raft is needed beyond 1500 m");
        Check(TravelTiers.For(25000f).Level == best && TravelTiers.At(best).IsWholeMap, "the last one reaches everything");
        for (int level = 1; level <= best; level++)
        {
            TravelTier before = TravelTiers.At(level - 1);
            TravelTier now = TravelTiers.At(level);
            Check(now.Level == level && now.Range > before.Range && now.LossForKilometre < before.LossForKilometre, $"{now.Name} is further and faster");
            Check(level == 1 || CoinsOf(now.Cost) > CoinsOf(before.Cost), $"{now.Name} costs more");
        }
    }

    private static void TestProfessionCosts()
    {
        string[] all = { "Miner", "Gatherer", "Hunter", "Fisherman", "Forester", "Farmer", "Cook", "Brewer" };
        foreach (string job in all)
        {
            for (int rank = 1; rank <= ProfessionCosts.HighestEfficiency; rank++)
            {
                Check(ProfessionCosts.ForEfficiency(job, rank).Count == 2, $"{job} has a cost for efficiency {rank}");
            }

            for (int level = 2; ProfessionCosts.HasLevels(job) && level <= ResearchTiers.Highest; level++)
            {
                Check(CoinsOf(ProfessionCosts.ForLevel(job, level)) == 25 * (level - 1), $"{job} level {level} is cheap");
            }
        }

        Check(new[] { 2, 3, 4, 5, 7, 8 }.All(level => ProfessionCosts.ForLevel("Miner", level)[1].Amount == 20), "20 bars for each level of the miners");
        Check(ProfessionCosts.ForLevel("Miner", 6)[1] == ("Eitr", 20), "refined eitr for the Mistlands");
        Check(Enumerable.Range(1, 5).All(rank => ProfessionCosts.ForEfficiency("Miner", rank)[1].Amount == 200), "200 bars for more from the miners");
        Check(ProfessionCosts.ForEfficiency("Forester", 1)[1] == ("Wood", 1000) && ProfessionCosts.ForEfficiency("Forester", 2)[1] == ("FineWood", 1200) && ProfessionCosts.ForEfficiency("Hunter", 2)[1] == ("BjornHide", 100), "much wood and bear hides");
        Check(ProfessionCosts.RankForOldLevel("Guard", 4) == 3 && ProfessionCosts.RankForOldLevel("Miner", 4) == 0, "guards keep what was paid");
        Check(ProfessionCosts.RankForOldLevel("Cook", 8) == ProfessionCosts.HighestEfficiency, "never more than the highest rank");
    }

    private static int CoinsOf(IReadOnlyList<(string Item, int Amount)> cost) => cost.Single(part => part.Item == "Coins").Amount;

    private static void TestHorn()
    {
        float[] tone = HornTone.Make(116f, 1.7f, 22050);
        Check(tone.All(sample => Math.Abs(sample) <= 1f) && tone.Max() > 0.3f, "loud enough, and never too loud");
        Check(Math.Abs(tone[0]) < 0.01f && Math.Abs(tone[tone.Length - 1]) < 0.01f, "starts and ends without a click");
    }

    private static void TestWeightedChoice()
    {
        const int rolls = 1000;
        Dictionary<string, int> shares = new Dictionary<string, int> { ["Deer"] = 60, ["Boar"] = 20, ["Lox"] = 20, ["Neck"] = 0 };
        List<string> picked = Enumerable.Range(0, rolls).Select(i => WeightedChoice.Pick(shares, new[] { "Deer", "Boar", "Neck" }, (i + 0.5f) / rolls)).ToList();
        Check(picked.Count(name => name == "Deer") == 750 && picked.Count(name => name == "Boar") == 250, "missing kinds give their share to the others");
        Check(WeightedChoice.Pick(shares, new[] { "Neck" }, 0.5f) == null, "nothing when only unwanted kinds are there");
        Check(WeightedChoice.Pick(shares, new[] { "Deer", "Boar" }, 1f) != null, "the highest number also gives something");
    }

    /// <summary>Digs a whole vein in the same steps as the game does.</summary>
    private static void TestVeinLastsAsLongAsPlanned()
    {
        const int parts = 130;
        const int times = 5;
        const float shift = 16f;
        System.Random dice = new System.Random(1);
        RockHealth health = RockHealth.Read(string.Empty, parts, 50f);
        int finds = 0;
        float seconds = 0f;
        while (health.PartsLeft > 0)
        {
            seconds += shift;
            finds += WorkMath.WholeAmount(MineMath.FindsEachSecond(parts, times, 30f) * shift, (float)dice.NextDouble());
            while (finds >= times && health.PartsLeft > 0)
            {
                finds -= times;
                health.BreakOne((float)dice.NextDouble());
            }
        }

        float days = seconds / MineMath.WorkSecondsEachDay;
        Check(days > 27f && days < 33f, $"a vein lasts about 30 days, was {days}");
        Check(Mathf.Abs(MineMath.StonesEachSecond(60f) * MineMath.WorkSecondsEachDay - 60f) < 0.01f, "60 stones each day");
    }

    private static void TestRockHealth()
    {
        RockHealth health = RockHealth.Read(string.Empty, 5, 50f);
        health.BreakOne(0f);
        health.BreakOne(1f);
        RockHealth read = RockHealth.Read(health.ToText(), 5, 50f);
        Check(health.PartsLeft == 3 && read.PartsLeft == 3, "the health of a rock is the same after saving");
        byte[] saved = Convert.FromBase64String(health.ToText());
        Check(saved.Length == 24 && BitConverter.ToInt32(saved, 0) == 5 && BitConverter.ToSingle(saved, 8) == 50f, "saved as the game does it");
    }

    private static void TestVeinDice()
    {
        const int size = 100;
        Check(VeinDice.Of(7, 3, -4).NextDouble() == VeinDice.Of(7, 3, -4).NextDouble(), "the same place always gives the same");
        int veins = Enumerable.Range(0, size * size).Count(i => VeinDice.Of(12345, i % size - 50, i / size - 50).NextDouble() < 0.08);
        Check(veins > 700 && veins < 900, $"8 % of the places have a vein, was {veins} of 10000");
    }

    private static void TestStoneFactor()
    {
        Check(Mathf.Approximately(MineMath.StoneFactor(0, 1), 1f), "the antler pickaxe is the normal one");
        Check(Mathf.Approximately(MineMath.StoneFactor(3, 1), 5.5f), "black metal gives 5.5 times as much");
        Check(MineMath.StoneFactor(3, 4) > 7f, "rank 4 of black metal gives more than 7 times as much");
    }

    private static void TestDaylight()
    {
        const double day = 1800.0;
        Check(Mathf.Abs(DayPlan.DaylightSeconds(0.0, day * 3.0, day) - 1260f * 3f) < 0.1f, "three whole days");
        Check(Mathf.Abs(DayPlan.DaylightSeconds(day * 5.5, day * 6.5, day) - 1260f) < 0.1f, "from noon to noon is one day of work");
        Check(DayPlan.DaylightSeconds(day * 2.9, day * 3.1, day) <= 0f, "nothing in the night");
    }

    private static void TestResearchTiers()
    {
        Check(ResearchTiers.All.Select((tier, index) => tier.Level == index + 1).All(isRight => isRight), "the levels are in order");
        Check(ResearchTiers.All.All(tier => tier.TownLevel <= CityLevels.Highest), "each level has a possible town level");
        Check(ResearchTiers.At(99).Level == ResearchTiers.Highest && ResearchTiers.At(0).Level == 1, "never outside the list");
        Check(HuntMath.BowDamageNeeded(1, 10f) <= 22f, "the first bow is enough for deer");
        Check(HuntMath.BowDamageNeeded(2, 500f) <= 32f && HuntMath.BowDamageNeeded(2, 500f) > 22f, "bears need a fine wood bow");
        Check(HuntMath.BowDamageNeeded(4, 80f) > 32f, "wolves need a stronger bow than bears");
    }

    private static void TestSorting()
    {
        (string Name, string Job)[] settlers = { ("Sigrid", "Cook"), ("astrid", "Miner"), ("Bjorn", "Cook") };
        string Sorted(SettlerOrder order) => string.Join(" ", SettlerSorting.Sort(settlers, order, settler => settler.Name, settler => settler.Job).Select(settler => settler.Name));
        Check(Sorted(SettlerOrder.NameUp) == "astrid Bjorn Sigrid", "from A to Z");
        Check(Sorted(SettlerOrder.NameDown) == "Sigrid Bjorn astrid", "from Z to A");
        Check(Sorted(SettlerOrder.Job) == "Bjorn Sigrid astrid", "by job, and by name inside a job");
        Check(Sorted(SettlerOrder.Hired) == "Sigrid astrid Bjorn", "as they were hired");
    }

    private static void TestAim()
    {
        Vector3 target = new Vector3(0f, 1f, 28f);
        const float speed = 35f;
        const float gravity = 5f;
        Vector3 direction = Aim.Direction(new Vector3(0f, 1.5f, 0f), target, speed, gravity);
        float seconds = target.z / (direction.z * speed);
        float height = 1.5f + direction.y * speed * seconds - 0.5f * gravity * seconds * seconds;
        Check(Mathf.Abs(height - target.y) < 0.1f, $"the arrow hits, was {height - target.y} m beside");
    }

    private static void TestBackAttack()
    {
        Check(BackAttack.IsSafe(180f, 0f) && BackAttack.IsSafe(-170f, 80f) && !BackAttack.IsSafe(45f, 0f), "only behind the enemy is safe");
        Check(BackAttack.IsBehind(200f, 0f) && !BackAttack.IsBehind(100f, 0f), "beside is not behind");
        Check(BackAttack.HasChance(80f, 0f, false, true) && !BackAttack.HasChance(30f, 0f, false, true), "during the slam only from the side");
        Check(BackAttack.HasChance(0f, 0f, false, false), "before the slam from everywhere");
        Check(!BackAttack.HasChance(180f, 0f, true, true) && !BackAttack.HasChance(180f, 0f, true, false), "not when the enemy turns with the settler");
    }

    private static void TestAttackPlace()
    {
        float[] nobody = new float[0];
        float Beside(float place, float other) => Mathf.Abs(Mathf.DeltaAngle(place, other));
        Check(Beside(AttackPlace.Choose(0f, 0f, false, nobody, _ => true), 180f) < 1f, "from behind when the enemy looks at the attacker but fights somebody else");
        Check(Beside(AttackPlace.Choose(0f, 0f, true, nobody, _ => true), 0f) < 1f, "straight on when the enemy fights the attacker");
        float second = AttackPlace.Choose(180f, 0f, false, new[] { 180f }, _ => true);
        Check(Beside(second, 180f) >= 50f && Beside(second, 0f) > 60f, $"beside the one who is already behind, was {second}");
        Check(Beside(AttackPlace.Choose(0f, 0f, false, nobody, place => Beside(place, 180f) > 40f), 180f) > 40f, "not where a wall is");
        Check(Beside(AttackPlace.Choose(10f, 0f, false, nobody, _ => false), 10f) < 0.1f, "stays when nothing is free");

        List<float> places = new List<float>();
        for (int i = 0; i < 5; i++)
        {
            places.Add(AttackPlace.Choose(i * 5f, 0f, i == 0, places, _ => true));
        }

        Check(places.SelectMany((place, index) => places.Skip(index + 1).Select(other => Beside(place, other))).Min() >= 45f, $"five attackers spread out: {string.Join(", ", places)}");
        Check(Beside(AttackPlace.StepTowards(350f, 100f, 45f), 35f) < 0.1f, "the short way around");
    }

    private static void TestVisitedPlaces()
    {
        VisitedPlaces places = new VisitedPlaces();
        Check(Enumerable.Range(0, 10).All(i => places.Visit(new Vector3(i * 2f, 0f, 0f))), "a way forward is always new");
        Check(!places.Visit(new Vector3(4f, 0f, 0f)), "the way back is not");
        Check(places.Visit(new Vector3(4f, 3f, 0f)), "the floor above is new");
        places.Forget();
        Check(places.Visit(Vector3.zero), "new again after forgetting");
    }

    private static void TestDoorway()
    {
        Doorway door = new Doorway(new Vector3(10f, 0f, 10f), Vector3.right, Vector3.forward, 1f);
        Vector3 start = new Vector3(10f, 0f, 8f);
        Check(door.IsCrossedBy(new[] { start, new Vector3(10f, 0f, 14f) }, 3f), "straight through");
        Check(!door.IsCrossedBy(new[] { start, new Vector3(16f, 0f, 8f) }, 3f), "past the door along the wall");
        Check(!door.IsCrossedBy(new[] { start, new Vector3(10f, 0f, 9.5f), new Vector3(16f, 0f, 9.5f) }, 9f), "up to the door and away again");
        Check(!door.IsCrossedBy(new[] { start, new Vector3(14f, 0f, 12f) }, 9f), "through the wall beside it is not through the door");
        Check(!door.IsCrossedBy(new[] { new Vector3(10f, 0f, 2f), new Vector3(10f, 0f, 14f) }, 3f), "not before somebody is near");
        Check(door.IsCrossedBy(new[] { new Vector3(12f, 0f, 9f), new Vector3(10f, 0f, 9f), new Vector3(10f, 0f, 14f) }, 4f), "around a corner");
    }

    private static void TestWayCorner()
    {
        Vector3 outwards = WayCorner.Outwards(new Vector3(0f, 0f, -5f), Vector3.zero, new Vector3(5f, 0f, 0f));
        Check(IsNear(outwards, new Vector3(-1f, 0f, 1f).normalized), "north and then east: the house is in the south-east");
        Check(WayCorner.Outwards(new Vector3(0f, 0f, -5f), Vector3.zero, new Vector3(0f, 2f, 5f)) == Vector3.zero, "straight on, up a stair");
        Check(WayCorner.Outwards(Vector3.zero, Vector3.zero, Vector3.right) == Vector3.zero, "two equal points");
    }

    private static void TestDailyLuck()
    {
        List<float> days = Enumerable.Range(0, 5000).Select(day => DailyLuck.Of(123456789L, day)).ToList();
        Check(Math.Abs(days.Average() - 1f) < 0.01f, "average luck is 1");
        Check(days.Min() > 0.599f && days.Max() < 1.401f, "never more than 40% better or worse");
        Check(days.Min() < 0.65f && days.Max() > 1.35f, "very good and very bad days exist");
        Check(days.Zip(days.Skip(1), (today, tomorrow) => Math.Abs(today - tomorrow)).Average() > 0.1f, "neighbouring days differ");
        Check(Math.Abs(DailyLuck.Of(1L, 7L) - DailyLuck.Of(2L, 7L)) > 0.0001f, "settlers differ");
        Check(DailyLuck.At(5L, 1800d * 3d + 1d, 1800d) == DailyLuck.At(5L, 1800d * 4d - 1d, 1800d), "the same luck all day");
    }

    private static void TestFollowPlaces()
    {
        Vector3 leader = new Vector3(5f, 2f, -3f);
        List<Vector3> places = FollowPlaces.Around(leader, Vector3.forward).ToList();
        float nearest = places.SelectMany((one, i) => places.Skip(i + 1).Select(other => Vector3.Distance(one, other))).Min();
        Check(places.Count == FollowPlaces.Count && nearest > 1.6f, $"nobody stands in somebody else, the nearest were {nearest} m apart");
        Check(places.All(place => Vector3.Distance(place, leader) > 1.8f), "nobody stands in the player");
        Check(places.Take(12).All(place => place.z < leader.z), "the best places are behind the player");
        Vector3 turned = FollowPlaces.TurnHeading(Vector3.forward, Vector3.back * 3f);
        Check(Vector3.Distance(turned, Vector3.back) < 0.001f && FollowPlaces.TurnHeading(Vector3.right, Vector3.zero) == Vector3.right, "they also turn around with the player");
    }

    private static void TestTax()
    {
        const double dayLength = 1800d;
        Check(TaxMath.CoinsFor(0f, 17) == 0, "hungry settlers pay nothing");
        Check(TaxMath.CoinsFor(20f, 1) == 1, "the worst food and home give 1 coin");
        Check(TaxMath.CoinsFor(170f, 20) == 10, "the best food and home give 10 coins");
        int middle = TaxMath.CoinsFor(90f, 9);
        Check(middle == 3, $"the middle gives much less than half, was {middle}");
        Check(TaxMath.CoinsFor(125f, 15) == 7 && TaxMath.CoinsFor(150f, 1) == 3, "both must be good to come close to 10");
        Check(Enumerable.Range(1, 16).All(comfort => TaxMath.CoinsFor(80f, comfort) <= TaxMath.CoinsFor(80f, comfort + 1)), "more comfort never gives less");

        List<double> hours = Enumerable.Range(0, 3000).Select(i => (TaxMath.TimeOf(i % 50 * 987654321L, i / 50, dayLength) / dayLength - i / 50 - 0.15) / 0.7 * 12.0).ToList();
        Check(hours.Min() >= -0.001 && hours.Max() <= 3.001, $"between 6:00 and 9:00, was {hours.Min()} to {hours.Max()}");
        Check(hours.Min() < 0.1 && hours.Max() > 2.9 && Math.Abs(hours.Average() - 1.5) < 0.1, "spread over the three hours");
        Check(TaxMath.DayOf(TaxMath.TimeOf(5L, 12L, dayLength), dayLength) == 12L, "on the right day");
    }

    private static void TestSmith()
    {
        Check(UpgradeCosts.HighestSmith == 5 && WorkMath.ArmourShare(0) == 0.5f && Math.Abs(WorkMath.ArmourShare(5) - 1f) < 0.0001f, "half of the armour first, and all of it in the end");
        Check(Math.Abs(WorkMath.ArmourShare(2) - 0.7f) < 0.0001f && WorkMath.ArmourShare(50) == 1f, "10% more each time, and never more than a player");
        Check(UpgradeCosts.ForArmour(1).SequenceEqual(new[] { ("Coins", 250), ("Bronze", 20), ("TrollHide", 20) }), "the first cost of the user");
        Check(UpgradeCosts.ForArmour(2).SequenceEqual(new[] { ("Coins", 350), ("Iron", 20), ("Chain", 10) }), "the second one");
        Check(UpgradeCosts.ForArmour(3).SequenceEqual(new[] { ("Coins", 500), ("Silver", 20), ("WolfPelt", 50) }), "the third one");
        Check(UpgradeCosts.ForArmour(4).SequenceEqual(new[] { ("Coins", 750), ("BlackMetal", 30), ("LoxPelt", 50) }), "the fourth one");
        Check(UpgradeCosts.ForArmour(5).SequenceEqual(new[] { ("Coins", 1000), ("FlametalNew", 50), ("AskHide", 50) }), "the last one");
        Check(Enumerable.Range(1, 5).All(level => UpgradeCosts.ForDamage(level).Take(2).SequenceEqual(UpgradeCosts.ForArmour(level).Take(2)) && UpgradeCosts.ForDamage(level)[2].Item != UpgradeCosts.ForArmour(level)[2].Item), "damage costs the same coins and bars, and something else");
    }

    private static void TestLookingAt()
    {
        Vector3[] gates = { new Vector3(0f, 0f, 20f), new Vector3(2f, 0f, 20f), new Vector3(0f, 0f, -20f), new Vector3(3f, 0f, 80f) };
        Check(LookedAt.Find(Vector3.zero, Vector3.forward, gates) == 0, "the one in the middle of the view");
        Check(LookedAt.Find(Vector3.zero, new Vector3(2f, 0f, 20f).normalized, gates) == 1, "not the one beside it");
        Check(LookedAt.Find(Vector3.zero, Vector3.right, gates) == LookedAt.Nothing, "nothing there");
        Check(LookedAt.Find(Vector3.zero, Vector3.back, gates) == 2, "never one behind the player");
        Check(LookedAt.Find(Vector3.zero, Vector3.forward, new Vector3[0]) == LookedAt.Nothing, "no gates");
    }

    private static void TestDoors()
    {
        Check(DoorStrength.HealthFactor(0, true) == 1f && DoorStrength.HealthFactor(0, false) == 1f, "normal doors without the upgrade");
        Check(DoorStrength.HealthFactor(5, true) == 11f, "1000% more for wood");
        Check(DoorStrength.HealthFactor(5, false) == 3.5f, "250% more for metal and stone");
        const float hitsWithoutUpgrade = 3f;
        Check(DoorStrength.HealthFactor(1, true) * hitsWithoutUpgrade == 9f, "9 hits in place of 3 after the first upgrade");
        Check(UpgradeCosts.HighestDoors == 5, "five levels");
        Check(UpgradeCosts.ForDoors(4)[0] == ("BlackMetal", 150) && UpgradeCosts.ForDoors(5).Count == 3, "the costs of the user");
        Check(DoorStrength.BuildingFactor(0) == 1f && DoorStrength.BuildingFactor(5) == 6f, "500% more for buildings at most");
        Check(UpgradeCosts.HighestDefensiveMeasures == 5, "five levels for buildings");
        Check(UpgradeCosts.ForDefensiveMeasures(1).SequenceEqual(new[] { ("Coins", 100), ("Wood", 200), ("Stone", 200) }), "no bars at first");
        Check(UpgradeCosts.ForDefensiveMeasures(5).SequenceEqual(new[] { ("Coins", 500), ("Wood", 200), ("Stone", 200), ("BlackMetal", 10) }), "the last one");
    }

    private static void TestCompass()
    {
        Check(Compass.DirectionOf(Vector3.zero, new Vector3(0f, 0f, 9f)) == "north", "north is +z");
        Check(Compass.DirectionOf(Vector3.zero, new Vector3(9f, 0f, 0f)) == "east", "east is +x");
        Check(Compass.DirectionOf(Vector3.zero, new Vector3(-9f, 0f, 1f)) == "west", "west is -x");
        Check(Compass.DirectionOf(Vector3.zero, new Vector3(-1f, 0f, -9f)) == "south", "south is -z");
        Check(Compass.DirectionOf(Vector3.zero, new Vector3(-9f, 0f, 9f)) == "north-west", "between north and west");
    }
}
