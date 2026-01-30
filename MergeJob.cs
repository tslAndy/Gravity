using System.Diagnostics.Contracts;
using JobSystem;

namespace Gravity;

public readonly struct MergeJob : IJobParallelFor
{
    private readonly Point[] mainPoints, bufferPoints;
    private readonly int     blockSize;

    public MergeJob(Point[] mainPoints, Point[] bufferPoints, int blockSize)
    {
        this.mainPoints   = mainPoints;
        this.bufferPoints = bufferPoints;
        this.blockSize    = blockSize;
    }
    
    public void Execute(int index)
    {
        int start = index * blockSize;
        int end   = Math.Min(start + blockSize, mainPoints.Length);
        Merge(start, end, start + blockSize / 2);
    }

    private void Merge(int start, int end, int split)
    {
        int mainId = start, leftId = start, rightId = split;
        int takenLeft = 0, takenRight = 0;

        while (leftId < split && rightId < end)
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

                int copyUntil = BinarySearch.Find(leftId, split, mainPoints[rightId].morton + 1, mainPoints);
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

                int copyUntil = BinarySearch.Find(rightId, end, mainPoints[leftId].morton + 1, mainPoints);
                Array.Copy(mainPoints, rightId, bufferPoints, mainId, copyUntil - rightId);
                mainId  += copyUntil - rightId;
                rightId =  copyUntil;
            }
        }

        Array.Copy(mainPoints, leftId, bufferPoints, mainId, split - leftId);
        mainId += split - leftId;
        Array.Copy(mainPoints, rightId, bufferPoints, mainId, end - rightId);
    }
}
