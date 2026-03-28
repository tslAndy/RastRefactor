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

    public static Vector4 Mul(this Matrix4x4 mat, Vector4 vec)
    {
        Vector4 r1 = new Vector4(mat.M11, mat.M21, mat.M31, mat.M41);
        Vector4 r2 = new Vector4(mat.M12, mat.M22, mat.M32, mat.M42);
        Vector4 r3 = new Vector4(mat.M13, mat.M23, mat.M33, mat.M43);
        Vector4 r4 = new Vector4(mat.M14, mat.M24, mat.M34, mat.M44);

        float x = Vector4.Dot(r1, vec);
        float y = Vector4.Dot(r2, vec);
        float z = Vector4.Dot(r3, vec);
        float w = Vector4.Dot(r4, vec);

        return new Vector4(x, y, z, w);
    }

    public static Vector4 MulDir(this Matrix4x4 mat, Vector4 vec)
    {
        Vector4 r1 = new Vector4(mat.M11, mat.M21, mat.M31, mat.M41);
        Vector4 r2 = new Vector4(mat.M12, mat.M22, mat.M32, mat.M42);
        Vector4 r3 = new Vector4(mat.M13, mat.M23, mat.M33, mat.M43);
        Vector4 r4 = new Vector4(mat.M14, mat.M24, mat.M34, mat.M44);

        r1.W = 0.0f;
        r2.W = 0.0f;
        r3.W = 0.0f;

        float x = Vector4.Dot(r1, vec);
        float y = Vector4.Dot(r2, vec);
        float z = Vector4.Dot(r3, vec);
        float w = Vector4.Dot(r4, vec);

        return new Vector4(x, y, z, w);
    }

    public static Matrix4x4 Mul(this Matrix4x4 a, Matrix4x4 b)
    {
        Vector4 r1 = new Vector4(a.M11, a.M21, a.M31, a.M41);
        Vector4 r2 = new Vector4(a.M12, a.M22, a.M32, a.M42);
        Vector4 r3 = new Vector4(a.M13, a.M23, a.M33, a.M43);
        Vector4 r4 = new Vector4(a.M14, a.M24, a.M34, a.M44);

        Vector4 c1 = new Vector4(b.M11, b.M12, b.M13, b.M14);
        Vector4 c2 = new Vector4(b.M21, b.M22, b.M23, b.M24);
        Vector4 c3 = new Vector4(b.M31, b.M32, b.M33, b.M34);
        Vector4 c4 = new Vector4(b.M41, b.M42, b.M43, b.M44);

        return new Matrix4x4
        {
            M11 = Vector4.Dot(r1, c1),
            M21 = Vector4.Dot(r1, c2),
            M31 = Vector4.Dot(r1, c3),
            M41 = Vector4.Dot(r1, c4),

            M12 = Vector4.Dot(r2, c1),
            M22 = Vector4.Dot(r2, c2),
            M32 = Vector4.Dot(r2, c3),
            M42 = Vector4.Dot(r2, c4),

            M13 = Vector4.Dot(r3, c1),
            M23 = Vector4.Dot(r3, c2),
            M33 = Vector4.Dot(r3, c3),
            M43 = Vector4.Dot(r3, c4),

            M14 = Vector4.Dot(r4, c1),
            M24 = Vector4.Dot(r4, c2),
            M34 = Vector4.Dot(r4, c3),
            M44 = Vector4.Dot(r4, c4),
        };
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

