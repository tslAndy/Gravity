using JobSystem;

namespace Gravity;

public readonly struct SortJob : IJobParallelFor
{
    private readonly Point[] mainPoints, bufferPoints;
    private readonly int     blockSize;

    public SortJob(Point[] mainPoints, Point[] bufferPoints, int blockSize)
    {
        this.mainPoints   = mainPoints;
        this.bufferPoints = bufferPoints;
        this.blockSize    = blockSize;
    }

    public void Execute(int index)
    {
        int start = index * blockSize;
        int end   = Math.Min(start + blockSize, mainPoints.Length);
        
        int blockLen = end - start;
        int step = GetRun(blockLen);
        for (int i = start; i < end; i += step)
            InsertionSort(i, Math.Min(i + step, end));

        while (step < blockLen)
        {
            step *= 2;
            for (int i = start; i < end - step / 2; i += step)
                Merge(i, Math.Min(i + step, end), i + step / 2);
        }
    }

    private void Merge(int start, int end, int split)
    {
        if (mainPoints[split - 1].morton <= mainPoints[split].morton)
            return;

        Array.Copy(mainPoints, start, bufferPoints, start, end - start);
        int mainId    = start, leftId     = start, rightId = split;
        int takenLeft = 0,     takenRight = 0;

        while (leftId < split && rightId < end)
        {
            if (bufferPoints[leftId].morton <= mainPoints[rightId].morton)
            {
                takenLeft++;
                takenRight = 0;

                if (takenLeft < 8)
                {
                    mainPoints[mainId++] = bufferPoints[leftId++];
                    continue;
                }

                int copyUntil = BinarySearch.Find(leftId, split, mainPoints[rightId].morton + 1, bufferPoints);

                Array.Copy(bufferPoints, leftId, mainPoints, mainId, copyUntil - leftId);
                mainId += copyUntil - leftId;
                leftId =  copyUntil;
            }
            else
            {
                takenRight++;
                takenLeft = 0;

                if (takenRight < 8)
                {
                    mainPoints[mainId++] = mainPoints[rightId++];
                    continue;
                }

                int copyUntil = BinarySearch.Find(rightId, end, bufferPoints[leftId].morton + 1, mainPoints);
                Array.Copy(mainPoints, rightId, mainPoints, mainId, copyUntil - rightId);
                mainId  += copyUntil - rightId;
                rightId =  copyUntil;
            }
        }

        Array.Copy(bufferPoints, leftId, mainPoints, mainId, split - leftId);
        mainId += split - leftId;
        Array.Copy(bufferPoints, rightId, mainPoints, mainId, end - rightId);
    }

    private void InsertionSort(int start, int end)
    {
        int sign = 0;
        int skip = start + 1;
        while (skip < end)
        {
            int delta = mainPoints[skip].morton - mainPoints[skip - 1].morton;
            int tempSign = sign | ((delta >> 30) & 0b10) | (((-delta) >> 31) & 0b1);
            if (tempSign == 0b11)
                break;
            sign = tempSign;
            skip++;
        }

        if (sign == 0b10)
        {
            Array.Reverse(mainPoints, start, skip - start);
        }

        for (int i = skip; i < end; i++)
        {
            Point temp = mainPoints[i];
            int insertIndex = i;
            for (int j = i - 1; j >= start; j--)
            {
                if (mainPoints[j].morton <= temp.morton)
                    break;
                mainPoints[j + 1] = mainPoints[j];
                insertIndex       = j;
            }
            mainPoints[insertIndex] = temp;
        }
    }

    private int GetRun(int n)
    {
        int r = 0;
        while (n >= 64)
        {
            r |=  n & 1;
            n >>= 1;
        }
        return n + r;
    }
}
