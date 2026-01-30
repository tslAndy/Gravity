using Raylib_cs;
using System.Numerics;
using JobSystem;

namespace Gravity;

public readonly struct MoveJob : IJobParallelFor
{
    private readonly Point[] points;
    private readonly Quad[] quads;

    public MoveJob(Point[] points, Quad[] quads)
    {
        this.points = points;
        this.quads = quads;
    }

    public void Execute(int index)
    {
        Point point = points[index];
        Span<Node> stack = stackalloc Node[50];
        stack[0] = new Node { quad = quads[0], quadId = 0 };

        Vector2 acc = Vector2.Zero;
        int stackIndex = 0;
        while (stackIndex >= 0)
        {
            Node node = stack[stackIndex];
            Vector2 delta = node.quad.massCenter - point.position;
            float distSqr = delta.LengthSquared();

            if ((distSqr * node.quad.radius * node.quad.radius > 0.25f) ||
                (distSqr > 0.04f && (!node.quad.isBranch) && node.quad.contentMorton != point.morton))
            {
                acc += node.quad.mass / (distSqr * (float)Math.Sqrt(distSqr)) * delta;
                stackIndex--;
                continue;
            }

            if (!node.quad.isBranch)
            {
                stackIndex--;
                continue;
            }

            int childId = node.quadId + node.quad.childOffset;
            stack[stackIndex] = new Node { quadId = childId + 3, quad = quads[childId + 3] };
            stack[stackIndex + 1] = new Node { quadId = childId + 2, quad = quads[childId + 2] };
            stack[stackIndex + 2] = new Node { quadId = childId + 1, quad = quads[childId + 1] };
            stack[stackIndex + 3] = new Node { quadId = childId, quad = quads[childId] };
            stackIndex += 3;
        }
        point.velocity += 0.0067f * Raylib.GetFrameTime() * acc;
        point.velocity.X = Math.Sign(point.velocity.X) * Math.Min(Math.Abs(point.velocity.X), 200);
        point.velocity.Y = Math.Sign(point.velocity.Y) * Math.Min(Math.Abs(point.velocity.Y), 200);
        point.position += point.velocity * Raylib.GetFrameTime();
        point.position.X = (4096f + point.position.X) % 4096f;
        point.position.Y = (4096f + point.position.Y) % 4096f;
        point.morton = (GetMorton((int)point.position.Y) << 1) | GetMorton((int)point.position.X);
        points[index] = point;
    }

    private int GetMorton(int num)
    {
        return
            (num & 1) | ((num & 2) << 1) | ((num & 4) << 2) |
            ((num & 8) << 3) | ((num & 16) << 4) | ((num & 32) << 5) |
            ((num & 64) << 6) | ((num & 128) << 7) | ((num & 256) << 8) |
            ((num & 512) << 9) | ((num & 1024) << 10) | ((num & 2048) << 11);
    }
    private struct Node
    {
        public Quad quad;
        public int quadId;
    }
}
