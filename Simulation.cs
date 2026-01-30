using System.Numerics;
using System.Diagnostics;
using JobSystem;

namespace Gravity;

public class Simulation
{
    private Quad[] mainQuads, bufferQuads;
    private Point[] mainPoints, bufferPoints;
    private int[] groupFirstPointId, groupFirstQuadId, groupQuadsUsed, insertId;
    private MergeRange[] mergeRanges = new MergeRange[4];

    public int pointsAmount = 300_000;
    public long elapsedMilliseconds;

    private JobHandle handle;

    private Stopwatch sw = new();

    public Simulation()
    {
        groupFirstPointId = new int[17];
        groupFirstQuadId = new int[17];
        groupQuadsUsed = new int[17];
        insertId = new int[17];

        int quadsAmount = GetQuadsAmount(pointsAmount);
        mainQuads = new Quad[quadsAmount];
        bufferQuads = new Quad[quadsAmount];

        mainPoints = new Point[pointsAmount];
        bufferPoints = new Point[pointsAmount];

        InitPoints();
    }

    private void ScheduleSorting()
    {
        SortJob sortJob = new SortJob(mainPoints, bufferPoints, pointsAmount / 8);
        MergeJob merge0 = new MergeJob(mainPoints, bufferPoints, pointsAmount / 4);
        MergeSearch search1 = new MergeSearch(bufferPoints, mergeRanges, pointsAmount / 2);
        RangedMergeJob merge1 = new RangedMergeJob(bufferPoints, mainPoints, mergeRanges);
        MergeSearch search2 = new MergeSearch(mainPoints, mergeRanges, pointsAmount);
        RangedMergeJob merge2 = new RangedMergeJob(mainPoints, bufferPoints, mergeRanges);

        handle = sortJob.Schedule(8, 4, handle);
        handle = merge0.Schedule(4, 4, handle);
        handle = search1.Schedule(2, 2, handle);
        handle = merge1.Schedule(4, 4, handle);
        handle = search2.Schedule(1, 1, handle);
        handle = merge2.Schedule(2, 2, handle);
    }

    private void ScheduleBuild()
    {
        SplitJob splitJob = new SplitJob(groupFirstPointId, groupFirstQuadId, bufferPoints);
        GroupJob groupJob = new GroupJob(groupFirstPointId, groupFirstQuadId, groupQuadsUsed, bufferPoints, mainQuads);
        PlanInsertJob planInsertJob = new PlanInsertJob(groupFirstPointId, groupFirstQuadId, groupQuadsUsed, insertId, mainQuads, bufferQuads);
        InsertJob insertJob = new InsertJob(groupFirstQuadId, groupQuadsUsed, insertId, mainQuads, bufferQuads);

        handle = splitJob.Schedule(handle);
        handle = groupJob.Schedule(16, 4, handle);
        handle = planInsertJob.Schedule(handle);
        handle = insertJob.Schedule(16, 4, handle);
    }

    private void ScheduleMove()
    {
        MoveJob moveJob = new MoveJob(bufferPoints, bufferQuads);
        handle = moveJob.Schedule(pointsAmount, 8, handle);
    }

    public void Run()
    {
        handle = default;

        sw.Restart();

        ScheduleSorting();
        ScheduleBuild();
        ScheduleMove();
        JobManager.RunJobs();

        sw.Stop();
        elapsedMilliseconds = sw.ElapsedMilliseconds;

        (mainPoints, bufferPoints) = (bufferPoints, mainPoints);
        (mainQuads, bufferQuads) = (bufferQuads, mainQuads);
    }

    private void InitPoints()
    {
        Random rand = new();

        const float minRad = 200f;
        const float maxRad = 1600f;
        const float maxSpeed = 15f;
        const float minMass = 0.01f;
        const float maxMass = 10f;

        mainPoints[0] = new Point
        {
            position = new Vector2(2048f, 2048f),
            mass = 3_000_000,
            morton = (GetMorton(2048) << 1) | GetMorton(2048)
        };

        for (int i = 1; i < pointsAmount; i++)
        {
            float rad = minRad + rand.NextSingle() * (maxRad - minRad);

            float angle = rand.NextSingle() * 360f;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            float rx = cos * rad;
            float ry = sin * rad;

            float dist = (float)Math.Sqrt(rx * rx + ry * ry);
            float mag = dist / maxRad * maxSpeed;

            float mass = minMass;
            //float mass = minMass + dist / maxRad * (maxMass - minMass);

            float vx = (float)Math.Sqrt(mag * mag / (1 + (rx * rx) / (ry * ry)));
            float vy = vx * Math.Abs(rx) / Math.Abs(ry);

            if (ry < 0)
            {
                if (rx < 0)
                {
                    vx = -vx;
                }
                else
                {
                    vx = -vx;
                    vy = -vy;
                }
            }
            else if (rx > 0)
            {
                vy = -vy;
            }

            float len = (float)Math.Sqrt(vx * vx + vy * vy);
            vx = vx / len * mag;
            vy = vy / len * mag;

            Vector2 position = new Vector2(2048f + rx, 2048f + ry);
            Vector2 velocity = new Vector2(vx, vy);
            int mort = (GetMorton((int)position.Y) << 1) | GetMorton((int)position.X);

            mainPoints[i] = new Point
            {
                position = position,
                velocity = velocity,
                mass = mass,
                morton = mort
            };
        }
    }

    private static int GetQuadsAmount(int pointsAmount)
    {
        int amount = pointsAmount * 4 + 1;
        while (pointsAmount > 1)
        {
            pointsAmount = (pointsAmount + 3) / 4;
            amount += pointsAmount * 4;
        }
        return amount + 1000;
    }

    private static int GetMorton(int num)
    {
        return
            (num & 1) | ((num & 2) << 1) | ((num & 4) << 2) |
            ((num & 8) << 3) | ((num & 16) << 4) | ((num & 32) << 5) |
            ((num & 64) << 6) | ((num & 128) << 7) | ((num & 256) << 8) |
            ((num & 512) << 9) | ((num & 1024) << 10) | ((num & 2048) << 11);
    }

    public Point this[int index] => mainPoints[index];
}
