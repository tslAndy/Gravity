using JobSystem;

namespace Gravity;

public readonly struct InsertJob : IJobParallelFor
{
    private readonly int[] groupFirstQuadId;
    private readonly int[] groupQuadsUsed;
    private readonly int[] insertId;
    private readonly Quad[] mainQuads, bufferQuads;

    public InsertJob(int[] groupFirstQuadId, int[] groupQuadsUsed, int[] insertId, Quad[] mainQuads, Quad[] bufferQuads)
    {
        this.groupFirstQuadId = groupFirstQuadId;
        this.groupQuadsUsed   = groupQuadsUsed;
        this.insertId         = insertId;
        this.mainQuads        = mainQuads;
        this.bufferQuads      = bufferQuads;
    }

    public void Execute(int index)
    {
        int fromStart = groupFirstQuadId[index] + 1;
        int fromEnd = fromStart + groupQuadsUsed[index] - 1;
        int toStart = insertId[index];

        Array.Copy(mainQuads, fromStart, bufferQuads, toStart, fromEnd - fromStart);
    }
}
