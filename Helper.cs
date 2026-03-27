using System.Numerics;

static class Helper
{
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

    // return lerp for pointA and lerp for pointB 
    // if lerp is less than zero point can not be clamped (in case of pointA)
    // or should not be added (in case of pointB)

    // затем делаем ту же проверку, но с новым значением a, и старым значением b 
    // если 0, то можно добавлять точку 
    // если меньше нуля, то нельзя
    public static float ClampEdge(Vector4 a, Vector4 b)
    {
        float ta = 0.0f;

        if (a.Z < 0.0f)
        {
            if (TryLerp(a.Z, b.Z, 0.0f, out float t))
                a = Vector4.Lerp(a, b, ta += (1.0f - ta) * t);
            else
                return -1.0f;
        }
        else if (a.Z > a.W)
        {
            if (TryLerp(a.Z, b.Z, a.W, out float t))
                a = Vector4.Lerp(a, b, ta += (1.0f - ta) * t);
            else
                return -1.0f;
        }

        if (a.X < -a.W)
        {
            if (TryLerp(a.X, b.X, -a.W, out float t))
                a = Vector4.Lerp(a, b, ta += (1.0f - ta) * t);
            else
                return -1.0f;
        }
        else if (a.X > a.W)
        {
            if (TryLerp(a.X, b.X, a.W, out float t))
                a = Vector4.Lerp(a, b, ta += (1.0f - ta) * t);
            else
                return -1.0f;
        }

        if (a.Y < -a.W)
        {
            if (TryLerp(a.Y, b.Y, -a.W, out float t))
                a = Vector4.Lerp(a, b, ta += (1.0f - ta) * t);
            else
                return -1.0f;
        }
        else if (a.Y > a.W)
        {
            if (TryLerp(a.Y, b.Y, a.W, out float t))
                a = Vector4.Lerp(a, b, ta += (1.0f - ta) * t);
            else
                return -1.0f;
        }

        return ta;
    }

    // try to clamp point p1 to be equal targ 
    public static bool TryLerp(float p1, float p2, float targ, out float t)
    {
        t = float.NaN;

        float d = p2 - p1;
        if (MathF.Abs(d) < 0.0001f)
            return false;

        float r = (targ - p1) / d;
        if (r < 0.0f || r > 1.0f)
            return false;

        t = r;
        return true;
    }

    public static Vector2 AsVec2(this Vector4 vec) => new Vector2(vec.X, vec.Y);
    public static Vector4 AsVec4(this Vector3 vec) => new Vector4(vec.X, vec.Y, vec.Z, 1.0f);
    public static Vector2 AsNorm(this Vector2 vec) => new Vector2(-vec.Y, vec.X);
}

