using System.Diagnostics.Contracts;
using JobSystem;

namespace Gravity;

public readonly struct RangedMergeJob : IJobParallelFor
{
    private readonly Point[] mainPoints, bufferPoints;
    private readonly MergeRange[] mergeRanges;

    public RangedMergeJob(Point[] mainPoints, Point[] bufferPoints, MergeRange[] mergeRanges)
    {
        this.mainPoints = mainPoints;
        this.bufferPoints = bufferPoints;
        this.mergeRanges = mergeRanges;
    }

    public void Execute(int index) => Merge(index);

    private void Merge(int index)
    {
        MergeRange mergeRange = mergeRanges[index];

        int mainId = mergeRange.realIndex, leftId = mergeRange.leftStart, rightId = mergeRange.rightStart;
        int takenLeft = 0, takenRight = 0;

        while (leftId < mergeRange.leftEnd && rightId < mergeRange.rightEnd)
        {
            if (mainPoints[leftId].morton <= mainPoints[rightId].morton)
            {
                takenLeft++;
                takenRight = 0;

                if (takenLeft < 8)
                {
                    bufferPoints[mainId++] = mainPoints[leftId++];
                    continue;
                }

                int copyUntil = BinarySearch.Find(leftId, mergeRange.leftEnd, mainPoints[rightId].morton + 1, mainPoints);
                Array.Copy(mainPoints, leftId, bufferPoints, mainId, copyUntil - leftId);

                mainId += copyUntil - leftId;
                leftId = copyUntil;
            }
            else
            {
                takenRight++;
                takenLeft = 0;

                if (takenRight < 8)
                {
                    bufferPoints[mainId++] = mainPoints[rightId++];
                    continue;
                }

                int copyUntil = BinarySearch.Find(rightId, mergeRange.rightEnd, mainPoints[leftId].morton + 1, mainPoints);
                Array.Copy(mainPoints, rightId, bufferPoints, mainId, copyUntil - rightId);
                mainId  += copyUntil - rightId;
                rightId =  copyUntil;
            }
        }

        Array.Copy(mainPoints, leftId, bufferPoints, mainId, mergeRange.leftEnd - leftId);
        mainId += mergeRange.leftEnd - leftId;
        Array.Copy(mainPoints, rightId, bufferPoints, mainId, mergeRange.rightEnd - rightId);
    }
}
