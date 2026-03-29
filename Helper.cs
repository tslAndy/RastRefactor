using System.Numerics;
using Raylib_cs;

static class Helper
{

    public static Matrix4x4 RotAxis(Vector3 n, float ang)
    {
        float s = MathF.Sin(ang);
        float c = MathF.Cos(ang);

        return new Matrix4x4
        {
            M11 = c + n.X * n.X * (1 - c),
            M21 = n.X * n.Y * (1 - c) - n.Z * s,
            M31 = n.X * n.Z * (1 - c) + n.Y * s,

            M12 = n.X * n.Y * (1 - c) + n.Z * s,
            M22 = c + n.Y * n.Y * (1 - c),
            M32 = n.Y * n.Z * (1 - c) - n.X * s,

            M13 = n.X * n.Z * (1 - c) - n.Y * s,
            M23 = n.Y * n.Z * (1 - c) + n.X * s,
            M33 = c + n.Z * n.Z * (1 - c),

            M44 = 1.0f
        };
    }

    public static Vector4 MulDir(Vector4 vec, Matrix4x4 mat)
    {
        mat.M41 = 0.0f;
        mat.M42 = 0.0f;
        mat.M43 = 0.0f;
        return Vector4.Transform(vec, mat);
    }

    public static (float, float, int) ClampEdge(Vector4 a, Vector4 b)
    {
        bool clampedA = ClampPointOnEdge(a, b, out float ta);
        if (!clampedA)
            return (0.0f, 0.0f, 0);

        bool clampedB = ClampPointOnEdge(b, a, out float tb);
        if (!clampedB || tb < 0.0001f)
            return (ta, 0.0f, 1);

        return (ta, 1.0f - tb, 2);
    }

    public static Vector2 AsVec2(this Vector4 vec) => new Vector2(vec.X, vec.Y);
    public static Vector2 AsVec2(this Vector3 vec) => new Vector2(vec.X, vec.Y);
    public static Vector3 AsVec3(this Vector4 vec) => new Vector3(vec.X, vec.Y, vec.Z);
    public static Vector4 AsVec4(this Vector3 vec) => new Vector4(vec.X, vec.Y, vec.Z, 1.0f);
    public static Vector2 AsNorm(this Vector2 vec) => new Vector2(-vec.Y, vec.X);

    public static bool IsObbInFrust(Span<Vector3> points, Span<Plane> planes)
    {
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 point = points[i];

            int j = 0;
            for (; j < planes.Length; j++)
            {
                if (planes[j].SignedDistance(point) > 0)
                    break;
            }

            if (j == planes.Length)
                return true;
        }

        return false;
    }

    private const float INV_COL = 1.0f / 255.0f;
    public static Vector4 AsVec4(this Color col) => new Vector4(col.R * INV_COL, col.G * INV_COL, col.B * INV_COL, col.A * INV_COL);
    public static Color AsColor(this Vector4 vec)
    {
        Vector4 temp = Vector4.Clamp(vec * 255.0f, Vector4.Zero, new Vector4(255.0f, 255.0f, 255.0f, 255.0f));
        return new Color((byte)temp.X, (byte)temp.Y, (byte)temp.Z, (byte)temp.W);
    }

    private static bool TryLerp(float pc, float pw, float dc, float dw, out float t)
    {
        t = 0.0f;
        float d = -dc + dw;
        if (MathF.Abs(d) < 0.0001f)
            return false;
        t = (pc - pw) / d;
        return 0.0f <= t && t <= 1.0f;
    }

    private static bool TryLerp(float pa, float pb, float targ, out float t)
    {
        t = 0.0f;

        float d = pb - pa;
        if (MathF.Abs(d) < 0.0001f)
            return false;

        t = (targ - pa) / d;
        if (t < 0.0f || t > 1.0f)
            return false;

        return true;
    }

    private static bool ClampPointOnEdge(Vector4 a, Vector4 b, out float ta)
    {
        ta = 0.0f;

        if (a.Z < 0.0f)
        {
            if (!TryLerp(a.Z, b.Z, 0.0001f, out float t))
                return false;
            a = Vector4.Lerp(a, b, t);
            ta += (1.0f - ta) * t;
        }
        else if (a.Z > a.W)
        {
            if (!TryLerp(a.Z, b.Z, a.W, out float t))
                return false;
            a = Vector4.Lerp(a, b, t);
            ta += (1.0f - ta) * t;
        }

        if (a.Y < -a.W)
        {
            if (!TryLerp(-a.Y, a.W, -(b.Y - a.Y), b.W - a.W, out float t))
                return false;
            a = Vector4.Lerp(a, b, t);
            ta += (1.0f - ta) * t;
        }
        else if (a.Y > a.W)
        {
            if (!TryLerp(a.Y, a.W, b.Y - a.Y, b.W - a.W, out float t))
                return false;
            a = Vector4.Lerp(a, b, t);
            ta += (1.0f - ta) * t;
        }

        if (a.X < -a.W)
        {
            if (!TryLerp(-a.X, a.W, -(b.X - a.X), b.W - a.W, out float t))
                return false;
            a = Vector4.Lerp(a, b, t);
            ta += (1.0f - ta) * t;
        }
        else if (a.X > a.W)
        {
            if (!TryLerp(a.X, a.W, b.X - a.X, b.W - a.W, out float t))
                return false;
            a = Vector4.Lerp(a, b, t);
            ta += (1.0f - ta) * t;
        }

        return true;
    }
}

