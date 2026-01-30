namespace Gravity;

public static class BinarySearch
{
    public static int Find(int start, int end, int threshold, Point[] arr)
    {
        int id = start, len = end + 1 - start;
        while (len > 1)
        {
            int half = len >> 1;
            id += (((arr[id + half - 1].morton - threshold) >> 31) & 1) * half;
            len -= half;
        }
        return id;
    }
}
