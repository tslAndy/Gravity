using System.Numerics;
using JobSystem;

namespace Gravity;

public readonly struct PlanInsertJob : IJob
{
    private readonly int[] groupFirstPointId;
    private readonly int[] groupFirstQuadId;
    private readonly int[] groupQuadsUsed;
    private readonly int[] insertId;
    private readonly Quad[] mainQuads, bufferQuads;

    public PlanInsertJob(int[] groupFirstPointId, int[] groupFirstQuadId, int[] groupQuadsUsed, int[] insertId, Quad[] mainQuads, Quad[] bufferQuads)
    {
        this.groupFirstPointId = groupFirstPointId;
        this.groupFirstQuadId  = groupFirstQuadId;
        this.groupQuadsUsed    = groupQuadsUsed;
        this.insertId          = insertId;
        this.mainQuads         = mainQuads;
        this.bufferQuads       = bufferQuads;
    }

    public void Execute()
    {
        int head = 5, tail = 9;

        Quad q1 = InsertTopQuad(0, ref head, ref tail);
        Quad q2 = InsertTopQuad(4, ref head, ref tail);
        Quad q3 = InsertTopQuad(8, ref head, ref tail);
        Quad q4 = InsertTopQuad(12, ref head, ref tail);

        float qm = q1.mass + q2.mass + q3.mass + q4.mass;
        Vector2 qmc = (q1.massCenter * q1.mass + q2.massCenter * q2.mass + q3.massCenter * q3.mass + q4.massCenter * q4.mass) / qm;
        Quad q0 = new Quad
        {
            radius = 0.000488281f,
            mass = qm,
            massCenter = qmc,
            childOffset = 1
        };

        bufferQuads[0] = q0;
        bufferQuads[1] = q1;
        bufferQuads[2] = q2;
        bufferQuads[3] = q3;
        bufferQuads[4] = q4;
    }

    private Quad InsertTopQuad(int groupId, ref int head, ref int tail)
    {
        Quad result = new Quad { radius = 0.000976562f };
        int len = groupQuadsUsed[groupId] + groupQuadsUsed[groupId + 1] + groupQuadsUsed[groupId + 2] + groupQuadsUsed[groupId + 3];
        if (len == 0)
            return result;

        if (len == 1)
        {
            if (groupQuadsUsed[groupId] == 1)
                result = mainQuads[groupFirstQuadId[groupId]];
            else if (groupQuadsUsed[groupId + 1] == 1)
                result = mainQuads[groupFirstQuadId[groupId + 1]];
            else if (groupQuadsUsed[groupId + 2] == 1)
                result = mainQuads[groupFirstQuadId[groupId + 2]];
            else
                result = mainQuads[groupFirstQuadId[groupId + 3]];
            result.radius = 0.000976562f;
            return result;
        }

        result.childOffset = head - (groupId / 4 + 1);

        Insert(groupId, head, ref tail, ref result);
        Insert(groupId + 1, head + 1, ref tail, ref result);
        Insert(groupId + 2, head + 2, ref tail, ref result);
        Insert(groupId + 3, head + 3, ref tail, ref result);

        head = tail;
        tail += 4;

        return result;
    }

    private void Insert(int groupId, int head, ref int tail, ref Quad parent)
    {
        int len = groupQuadsUsed[groupId];
        if (len == 0)
        {
            bufferQuads[head] = new Quad { radius = 0.001953125f };
            return;
        }

        Quad quad = mainQuads[groupFirstQuadId[groupId]];
        parent.massCenter = (parent.massCenter * parent.mass + quad.massCenter * quad.mass) / (parent.mass + quad.mass);
        parent.mass += quad.mass;

        if (len == 1)
        {
            bufferQuads[head] = quad;
            return;
        }

        quad.childOffset = tail - head;
        insertId[groupId] = tail;
        tail += groupQuadsUsed[groupId] - 1;
        bufferQuads[head] = quad;
    }
}
