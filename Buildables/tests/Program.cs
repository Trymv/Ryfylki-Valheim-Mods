using System;
using System.Collections.Generic;
using System.Linq;
using RyfylkiBuildables.Common;
using RyfylkiBuildables.Geometry;
using UnityEngine;

internal static class Program
{
    private static int s_failed;

    private static int Main()
    {
        TestFillReachesGround();
        TestRungsEndAtTop();
        TestGripsStayOnRungs();
        TestGripsMoveSmoothly();
        TestOneSideAlwaysHolds();
        TestLimbsKeepTheirLength();
        TestWantedNumberHangsInAir();
        TestQuestionInCircleEnds();
        TestLowerRowLimitWaits();
        TestBodyFitsThroughTrapdoor();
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

    private static void TestBodyFitsThroughTrapdoor()
    {
        const float BodyRadius = 0.3f;
        for (float offset = -HatchGap.Reach; offset <= HatchGap.Reach; offset += 0.05f)
        {
            Vector2 place = new Vector2(offset, -offset * 0.5f);
            Vector2 moved = place + HatchGap.FindMove(place);
            Check(Mathf.Max(Mathf.Abs(moved.x), Mathf.Abs(moved.y)) + BodyRadius < 0.5f, $"a body at {offset} fits through the trapdoor");
        }

        Check(HatchGap.FindMove(new Vector2(0.05f, 0f)) == Vector2.zero, "a body in the middle does not move");
        Check(HatchGap.FindMove(new Vector2(1f, 0f)) == Vector2.zero, "a body beside the trapdoor does not move");
        Check(HatchGap.ShareOfMove(1f, 1.85f) == 1f && HatchGap.ShareOfMove(0f, 1.85f) == 1f, "all of the move in the opening");
        Check(HatchGap.ShareOfMove(3f, 1.85f) == 0f && HatchGap.ShareOfMove(-1f, 1.85f) == 0f, "no move far from the trapdoor");
    }

    private static void TestLowerRowLimitWaits()
    {
        Check(RowLimit.Next(2, 5, false) == 5, "a higher number counts at once");
        Check(RowLimit.Next(10, 3, false) == 10, "a lower number waits");
        Check(RowLimit.Next(10, 3, true) == 3, "a lower number counts in a new world");
    }

    private static void TestFillReachesGround()
    {
        for (float gap = 0f; gap < 40f; gap += 0.13f)
        {
            foreach (float height in new[] { 1f, 2f, 3.5f, 6f })
            {
                List<StackedPart> parts = ScaffoldStack.FillDown(gap, height, 1f);
                float bottom = parts.Count == 0 ? 0f : parts.Last().Bottom;
                Check(gap + bottom <= 0.051f, $"gap {gap}, height {height}: reaches the ground");
                Check(gap + bottom > -1f, $"gap {gap}, height {height}: not deep in the ground");
                float top = 0f;
                foreach (StackedPart part in parts)
                {
                    Check(Mathf.Abs(part.Bottom + part.Height - top) < 0.001f, $"gap {gap}: no space between parts");
                    top = part.Bottom;
                }
            }
        }

        Check(ScaffoldStack.FillDown(0f, 2f, 1f).Count == 0, "nothing on level ground");
        Check(ScaffoldStack.FillDown(8f, 2f, 1f).Count == 4, "8 m is four of 2 m");
    }

    private static void TestRungsEndAtTop()
    {
        for (float height = 1f; height <= 20f; height += 0.5f)
        {
            float spacing = LadderRungs.Spacing(height);
            Check(Mathf.Abs((spacing * LadderRungs.Count(height)) - height) < 0.001f, $"top rung at {height}");
            Check(spacing > 0.24f && spacing < 0.36f, $"spacing {spacing} at {height}");
        }
    }

    private static void TestGripsStayOnRungs()
    {
        for (float body = 0f; body < 6f; body += 0.01f)
        {
            foreach (bool isOther in new[] { false, true })
            {
                GripPlan grip = GripPlan.For(body, 0.3f, 1.7f, isOther);
                float rungs = grip.Height / 0.3f;
                Check(grip.Lift > 0.001f || Mathf.Abs(rungs - Mathf.Round(rungs)) < 0.01f, $"hand at {grip.Height} holds a rung");
                Check(grip.Height - body > 1.3f && grip.Height - body < 1.9f, $"hand {grip.Height - body} above the soles");
                float foot = GripPlan.For(body, 0.3f, 0.3f, isOther).Height - body;
                Check(foot > -0.1f && foot < 0.45f, $"foot {foot} above the soles");
            }
        }
    }

    private static void TestGripsMoveSmoothly()
    {
        float before = GripPlan.For(0f, 0.3f, 1.7f, true).Height;
        for (float body = 0f; body < 6f; body += 0.005f)
        {
            float now = GripPlan.For(body, 0.3f, 1.7f, true).Height;
            Check(Mathf.Abs(now - before) < 0.03f, $"no jump at {body}");
            before = now;
        }
    }

    private static void TestOneSideAlwaysHolds()
    {
        for (float body = 0f; body < 6f; body += 0.01f)
        {
            bool isHolding = GripPlan.For(body, 0.3f, 1.7f, false).Lift < 0.01f || GripPlan.For(body, 0.3f, 1.7f, true).Lift < 0.01f;
            Check(isHolding, $"one hand holds at {body}");
        }
    }

    /// <summary>As when Building Tools read Alt to answer, and that asked Building Tools again. The game closed because of it.</summary>
    private static void TestQuestionInCircleEnds()
    {
        int timesAsked = 0;
        GuardedQuestion question = null;
        question = new GuardedQuestion(() =>
        {
            timesAsked++;
            Check(question.IsAsking, "knows that it is asking");
            return !question.Ask();
        });
        Check(question.Ask() && timesAsked == 1, "asked once in a circle");
        Check(question.Ask() && timesAsked == 2 && !question.IsAsking, "can be asked again");
    }

    /// <summary>With the formula of the game: a piece keeps the support of its neighbour, less the loss for the distance.</summary>
    private static void TestWantedNumberHangsInAir()
    {
        foreach (float length in new[] { 2f, 4f })
        {
            for (int wanted = 1; wanted <= 40; wanted++)
            {
                float loss = ReachInAir.LossPerMetre(wanted, length);
                float fromGround = 100f * Mathf.Pow(1f - (loss * (length + 0.1f)), wanted);
                Check(fromGround >= 10f, $"{wanted} scaffoldings hold");
                Check(wanted > 6 || fromGround * (1f - (loss * (length + 0.1f))) < 10f, $"not more than {wanted} scaffoldings hold");
                foreach (float start in new[] { 100f, 20f })
                {
                    float support = start;
                    for (int i = 0; i < wanted; i++)
                    {
                        support -= loss * (length + 0.1f) * support;
                    }

                    Check(support >= 2f, $"{wanted} of {length} m hang from {start}: {support}");
                }
            }
        }
    }

    private static void TestLimbsKeepTheirLength()
    {
        System.Random random = new System.Random(1);
        for (int i = 0; i < 2000; i++)
        {
            Vector3 target = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * 2f;
            Vector3 end = LimbBend.ReachablePoint(Vector3.zero, target, 0.3f, 0.27f);
            Vector3 joint = LimbBend.FindJoint(Vector3.zero, end, 0.3f, 0.27f, new Vector3(0.3f, -1f, 0.2f));
            Check(Mathf.Abs(joint.magnitude - 0.3f) < 0.002f, "upper length");
            Check(Mathf.Abs((end - joint).magnitude - 0.27f) < 0.002f, "lower length");
        }
    }
}
