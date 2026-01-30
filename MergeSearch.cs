using JobSystem;

namespace Gravity;

public readonly struct MergeSearch : IJobParallelFor
{
    private readonly Point[] mainPoints;
    private readonly MergeRange[] mergeRanges;
    private readonly int blockSize;

    public MergeSearch(Point[] mainPoints, MergeRange[] mergeRanges, int blockSize)
    {
        this.mainPoints = mainPoints;
        this.mergeRanges = mergeRanges;
        this.blockSize = blockSize;
    }

    public void Execute(int index)
    {
        int start = blockSize * index;
        int end = start + blockSize;

        int split = (start + end) / 2;

        int thresholdId = (start + split) / 2;
        int threshold = mainPoints[thresholdId].morton;

        int rightId = BinarySearch.Find(split, end, threshold + 1, mainPoints);

        MergeRange left = new MergeRange
        {
            leftStart = start,
            leftEnd = thresholdId,
            rightStart = split,
            rightEnd = rightId,
            realIndex = start
        };

        MergeRange right = new MergeRange
        {
            leftStart = thresholdId,
            leftEnd = split,
            rightStart = rightId,
            rightEnd = end,
            realIndex = thresholdId + rightId - split
        };

        mergeRanges[index * 2] = left;
        mergeRanges[index * 2 + 1] = right;
    }
}
