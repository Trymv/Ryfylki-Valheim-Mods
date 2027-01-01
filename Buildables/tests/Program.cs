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
        TestThinBlock();
        TestStepBlock();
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

    private static void TestThinBlock()
    {
        SolidMesh thin = ThinBlock.From(CreateBlock(1f, 0f));
        Check(Mathf.Abs(VolumeOf(thin) - 1f) < 0.001f, "the thin block has half of the volume");
        Check(thin.Vertices.TrueForAll(vertex => Mathf.Abs(vertex.Position.z) < 0.2501f), "the thin block is half as thick");

        // One metre is one step in the texture of the test block, and it must stay so.
        for (int i = 0; i < thin.Triangles.Count; i += 3)
        {
            Vector3 edge = thin.PositionAt(i + 1) - thin.PositionAt(i);
            Vector2 inTexture = thin.Vertices[thin.Triangles[i + 1]].Uv - thin.Vertices[thin.Triangles[i]].Uv;
            Check(Mathf.Abs(edge.magnitude - inTexture.magnitude) < 0.001f, "the texture of the thin block is not stretched");
        }
    }

    private static void TestStepBlock()
    {
        foreach (float halfLength in new[] { 0.5f, 1f })
        {
            SolidMesh step = StepBlock.From(CreateBlock(halfLength, 0f), halfLength);
            Check(Mathf.Abs(VolumeOf(step) - (halfLength * 2f * 11f / 16f)) < 0.001f, "the step block has eleven sixteenths of the volume");
            Check(step.Vertices.TrueForAll(vertex => HeightAt(vertex.Position.z) > vertex.Position.y - 0.001f), "nothing sticks out above the steps");

            // Ends that bulge do not meet the folded sides by themselves.
            const float Bulge = 0.08f;
            SolidMesh uneven = StepBlock.From(CreateBlock(halfLength, Bulge), halfLength);
            Check(Mathf.Abs(OpeningOf(uneven)) < 0.001f, "the ends of an uneven step block are closed");
        }
    }

    private static float HeightAt(float depth)
    {
        if (depth < 0.001f)
        {
            return 0.5f;
        }

        return depth < 0.251f ? 0f : -0.25f;
    }

    /// <summary>A block of 1 m with own corners for each side, and a texture where one metre is one step.</summary>
    /// <param name="bulge">How far the middle of both ends sticks out.</param>
    private static SolidMesh CreateBlock(float halfLength, float bulge)
    {
        SolidMesh block = new SolidMesh();
        foreach (Vector3 normal in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
        {
            Vector3 across = normal.x == 0f ? Vector3.right : Vector3.up;
            Vector3 along = Vector3.Cross(normal, across);
            float halfAcross = normal.x == 0f ? halfLength : 0.5f;
            Vector3 middle = normal * (normal.x == 0f ? 0.5f : halfLength + bulge);
            int first = block.Vertices.Count;
            AddCorner(0f, 0f);
            foreach ((float a, float b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
            {
                AddCorner(a * halfAcross, b * 0.5f);
            }

            for (int i = 0; i < 4; i++)
            {
                block.Triangles.AddRange(new[] { first, first + 1 + i, first + 1 + ((i + 1) % 4) });
            }

            void AddCorner(float a, float b)
            {
                bool isMiddle = a == 0f && b == 0f;
                Vector3 place = (isMiddle || normal.x == 0f ? middle : normal * halfLength) + (across * a) + (along * b);
                block.Add(new SolidVertex { Position = place, Normal = normal, Tangent = new Vector4(1f, 0f, 0f, 1f), Uv = new Vector2(a, b) });
            }
        }

        return block;
    }

    private static float VolumeOf(SolidMesh mesh)
    {
        float volume = 0f;
        for (int i = 0; i < mesh.Triangles.Count; i += 3)
        {
            volume += Vector3.Dot(mesh.PositionAt(i), Vector3.Cross(mesh.PositionAt(i + 1), mesh.PositionAt(i + 2))) / 6f;
        }

        return volume;
    }

    /// <summary>The sides of a closed model point equally much in all directions, so their sum is zero.</summary>
    private static float OpeningOf(SolidMesh mesh)
    {
        Vector3 sum = Vector3.zero;
        Vector3 sumAtEnd = Vector3.zero;
        for (int i = 0; i < mesh.Triangles.Count; i += 3)
        {
            Vector3 area = Vector3.Cross(mesh.PositionAt(i + 1) - mesh.PositionAt(i), mesh.PositionAt(i + 2) - mesh.PositionAt(i));
            sum += area;
            sumAtEnd += area * mesh.CenterOf(i).x;
        }

        // Both ends are alike, so the second sum finds openings that would cancel each other out in the first one.
        return sum.magnitude + Mathf.Abs(sumAtEnd.y) + Mathf.Abs(sumAtEnd.z);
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
