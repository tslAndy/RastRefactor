using System.Numerics;

struct TrigIterator
{
    public int start_x, start_y, end_x, end_y;

    private float ist;
    private Vector2 a, b, c;
    private Vector2 n1, n2, n3;

    public TrigIterator(
            Vector4 pa, Vector4 pb, Vector4 pc,
            int width, int height)
    {
        a = pa.AsVec2() * new Vector2(width, height);
        b = pb.AsVec2() * new Vector2(width, height);
        c = pc.AsVec2() * new Vector2(width, height);

        n1 = (b - a).AsNorm();
        n2 = (c - b).AsNorm();
        n3 = (a - c).AsNorm();

        Vector2 min = Vector2.Min(Vector2.Min(a, b), c);
        Vector2 max = Vector2.Max(Vector2.Max(a, b), c);

        ist = 1.0f / (Vector2.Cross(c - a, b - a));

        start_x = Math.Clamp((int)MathF.Floor(min.X), 0, width);
        start_y = Math.Clamp((int)MathF.Floor(min.Y), 0, height);
        end_x = Math.Clamp((int)MathF.Ceiling(max.X), 0, width);
        end_y = Math.Clamp((int)MathF.Ceiling(max.Y), 0, height);
    }

    public (bool, Vector3) SampleWeights(int x, int y)
    {
        Vector2 p = new Vector2(x, y);

        float s1 = Vector2.Dot(p - a, n1);
        float s2 = Vector2.Dot(p - b, n2);
        float s3 = Vector2.Dot(p - c, n3);

        if (s1 > 0 || s2 > 0 || s3 > 0)
            return (false, Vector3.NaN);

        float sa = Vector2.Cross(c - p, b - p);
        float sb = Vector2.Cross(a - p, c - p);
        float sc = Vector2.Cross(b - p, a - p);

        float wa = sa * ist;
        float wb = sb * ist;
        float wc = sc * ist;
        return (true, new Vector3(wa, wb, wc));
    }
}
