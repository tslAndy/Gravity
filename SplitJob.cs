using JobSystem;

namespace Gravity;

public readonly struct SplitJob : IJob
{
    private readonly int[] groupFirstPointId;
    private readonly int[] groupFirstQuadId;
    private readonly Point[] points;

    public SplitJob(int[] groupFirstPointId, int[] groupFirstQuadId, Point[] points)
    {
        this.groupFirstPointId = groupFirstPointId;
        this.groupFirstQuadId  = groupFirstQuadId;
        this.points            = points;
    }

    public void Execute()
    {
        /*
          also can be optimized:
          find middle index (at 8)
          find in two threads (at 4 and 12)
          find in four threads (2 6 10 14)
          and so on
         */

        groupFirstPointId[16] = points.Length;
        groupFirstPointId[8] = FindId(0, 16, 8388608);
        groupFirstPointId[4] = FindId(0, 8, 4194304);
        groupFirstPointId[2] = FindId(0, 4, 2097152);
        groupFirstPointId[1] = FindId(0, 2, 1048576);
        groupFirstPointId[3] = FindId(2, 4, 3145728);
        groupFirstPointId[6] = FindId(4, 8, 6291456);
        groupFirstPointId[5] = FindId(4, 6, 5242880);
        groupFirstPointId[7] = FindId(6, 8, 7340032);
        groupFirstPointId[12] = FindId(8, 16, 12582912);
        groupFirstPointId[10] = FindId(8, 12, 10485760);
        groupFirstPointId[9] = FindId(8, 10, 9437184);
        groupFirstPointId[11] = FindId(10, 12, 11534336);
        groupFirstPointId[14] = FindId(12, 16, 14680064);
        groupFirstPointId[13] = FindId(12, 14, 13631488);
        groupFirstPointId[15] = FindId(14, 16, 15728640);

        int offset = 0;
        for (int i = 0; i < 16; i++)
        {
            groupFirstQuadId[i] = offset;
            int pointsAmount = groupFirstPointId[i + 1] - groupFirstPointId[i];
            offset += GetQuadsAmount(pointsAmount);
        }
        groupFirstQuadId[16] = offset;
    }

    private int FindId(int start, int end, int threshold)
    {
        return BinarySearch.Find(groupFirstPointId[start], groupFirstPointId[end], threshold, points);
    }

    private int GetQuadsAmount(int pointsAmount)
    {
        if (pointsAmount < 2)
            return pointsAmount;

        int amount = pointsAmount * 4 + 1;
        while (pointsAmount > 1)
        {
            pointsAmount = (pointsAmount + 3) / 4;
            amount += pointsAmount * 4;
        }
        return amount;
    }
}
