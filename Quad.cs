using System.Numerics;

public struct Quad
{
    public Vector2 massCenter;
    public float mass, radius;


    private int data;
    public int childOffset
    {
        get => data & 16777215;
        set => data = (data & -16777216) | 16777216 | value;
    }

    public int contentMorton
    {
        get => data & 16777215;
        set => data = (data & -33554432) | value;
    }

    public int parentOffset
    {
        get => data >> 25;
        set => data = (data & -2113929217) | (value << 25);
    }

    public bool isBranch => (data & 16777216) != 0;
}
