using System.Numerics;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using JobSystem;

namespace Gravity;

public readonly struct GroupJob : IJobParallelFor
{
    private readonly int[] groupFirstPointId;
    private readonly int[] groupFirstQuadId;
    private readonly int[] groupQuadsUsed;

    private readonly Point[] points;
    private readonly Quad[] quads;

    public GroupJob(int[] groupFirstPointId, int[] groupFirstQuadId, int[] groupQuadsUsed, Point[] points, Quad[] quads)
    {
        this.groupFirstPointId = groupFirstPointId;
        this.groupFirstQuadId  = groupFirstQuadId;
        this.groupQuadsUsed    = groupQuadsUsed;
        this.points            = points;
        this.quads             = quads;
    }

    public void Execute(int index)
    {
        Build(index);
        Update(index);
    }

    private void Build(int index)
    {
        ArraySegment<Point> pointSeg = GetPointSeg(index);
        ArraySegment<Quad> quadSeg = GetQuadSeg(index);

        if (pointSeg.Count == 0)
        {
            groupQuadsUsed[index] = 0;
            return;
        }

        quadSeg[0] = new Quad { radius = 0.001953125f };

        Span<Node> stack = stackalloc Node[11];
        stack[10] = new Node { quad = quadSeg[0], quadId = 0 };
        int depth = 10;
        int stackMorton = 0;
        int emptyQuadId = 1;

        int pointId = 0;
        while (pointId < pointSeg.Count)
        {
            Point point = pointSeg[pointId];
            depth = GetCommonDepth(point.morton, stackMorton, depth);
            stackMorton = point.morton;
            Node node = stack[depth];
            
            while (node.quad.isBranch)
            {
                int offset = GetOffset(point.morton, depth - 1);
                node.quadId += node.quad.childOffset + offset;
                node.quad = quadSeg[node.quadId];
                stack[depth - 1] = node;
                depth--;
            }

            if (node.quad.mass < 0.001f || depth == 0)
            {
                node.quad.massCenter =
                    (node.quad.massCenter * node.quad.mass +
                     point.position * point.mass) /
                    (node.quad.mass + point.mass);
                node.quad.mass += point.mass;
                node.quad.contentMorton = point.morton;
                stack[depth] = node;
                quadSeg[node.quadId] = node.quad;

                pointId++;
                continue;
            }

            Quad extract = node.quad;
            extract.radius *= 2f;

            node.quad.mass = 0f;
            node.quad.massCenter = Vector2.Zero;
            node.quad.childOffset = emptyQuadId - node.quadId;
            stack[depth] = node;

            quadSeg[node.quadId] = node.quad;

            float halfRadius = node.quad.radius * 2f;
            quadSeg[emptyQuadId] = new Quad
            {
                radius = halfRadius,
                parentOffset = ExtractOffsetPart(node.quad.childOffset, 0)
            };
            quadSeg[emptyQuadId + 1] = new Quad
            {
                radius = halfRadius,
                parentOffset = ExtractOffsetPart(node.quad.childOffset, 1)
            };
            quadSeg[emptyQuadId + 2] = new Quad
            {
                radius = halfRadius,
                parentOffset = ExtractOffsetPart(node.quad.childOffset, 2)
            };
            quadSeg[emptyQuadId + 3] = new Quad
            {
                radius = halfRadius,
                parentOffset = ExtractOffsetPart(node.quad.childOffset, 3)
            };

            int extractOffset = GetOffset(extract.contentMorton, depth - 1);
            extract.parentOffset = ExtractOffsetPart(node.quad.childOffset, extractOffset);
            quadSeg[emptyQuadId + extractOffset] = extract;

            int pointOffset = GetOffset(point.morton, depth - 1);
            node.quadId = emptyQuadId + pointOffset;
            node.quad = quadSeg[node.quadId];
            stack[depth - 1] = node;
            depth--;
            emptyQuadId += 4;
        }

        groupQuadsUsed[index] = emptyQuadId;
    }

    private void Update(int index)
    {
        int emptyQuadId = groupQuadsUsed[index];
        if (emptyQuadId < 2)
            return;

        ArraySegment<Quad> quadSeg = GetQuadSeg(index);

        Span<QuadMerge> stack = stackalloc QuadMerge[50];
        int stackCount = 0;

        for (int i = emptyQuadId - 4; i > 0; i -= 4)
        {
            int popIndex = 0;
            while (popIndex < stackCount && i <= stack[popIndex].parentId)
            {
                QuadMerge merge = stack[popIndex];
                Quad quad = quadSeg[merge.parentId];
                quad.massCenter = (quad.massCenter * quad.mass + merge.massCenter * merge.mass) / (quad.mass + merge.mass);
                quad.mass += merge.mass;
                quadSeg[merge.parentId] = quad;
                popIndex++;
            }

            if (popIndex != 0)
            {
                for (int j = popIndex; j < stackCount; j++)
                    stack[j - popIndex] = stack[j];
                stackCount -= popIndex;
            }

            Quad q1 = quadSeg[i], q2 = quadSeg[i + 1], q3 = quadSeg[i + 2], q4 = quadSeg[i + 3];

            float qmass = q1.mass + q2.mass + q3.mass + q4.mass;
            Vector2 qmassCenter =
                ((q1.massCenter * q1.mass +
                  q2.massCenter * q2.mass +
                  q3.massCenter * q3.mass +
                  q4.massCenter * q4.mass) /
                 qmass);
            int qparentId = i - MergeOffset(q1.parentOffset, q2.parentOffset, q3.parentOffset, q4.parentOffset);

            int insertIndex = 0;
            while (insertIndex < stackCount && qparentId < stack[insertIndex].parentId)
                insertIndex++;
            for (int j = stackCount - 1; j >= insertIndex; j--)
                stack[j + 1] = stack[j];
            stack[insertIndex] = new QuadMerge { massCenter = qmassCenter, mass = qmass, parentId = qparentId };
            stackCount++;
        }

        QuadMerge finalMerge = stack[0];
        Quad finalQuad = quadSeg[0];
        finalQuad.mass = finalMerge.mass;
        finalQuad.massCenter = finalMerge.massCenter;
        quadSeg[0] = finalQuad;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ExtractOffsetPart(int offset, int index)
    {
        return (offset >> ((3 - index) * 6)) & 0b111111;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int MergeOffset(int part1, int part2, int part3, int part4)
    {
        return (part1 << 18) | (part2 << 12) | (part3 << 6) | part4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ArraySegment<Quad> GetQuadSeg(int index)
    {
        int start = groupFirstQuadId[index];
        int end = groupFirstQuadId[index + 1];

        return new ArraySegment<Quad>(quads, start, end - start);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ArraySegment<Point> GetPointSeg(int index)
    {
        int start = groupFirstPointId[index];
        int end = groupFirstPointId[index + 1];
        return new ArraySegment<Point>(points, start, end - start);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetCommonDepth(int morton1, int morton2, int depth)
    {
        int comp = (morton1 ^ morton2) >> (depth << 1);
        for (; depth < 10; depth++)
        {
            if (comp == 0)
                break;
            comp >>= 2;
        }
        return depth;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetOffset(int morton, int depth)
    {
        return (morton >> (depth << 1)) & 3;
    }

    private struct Node
    {
        public Quad quad;
        public int quadId;
    }

    private struct QuadMerge
    {
        public Vector2 massCenter;
        public float mass;
        public int parentId;
    }
}
