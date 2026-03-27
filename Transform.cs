using System.Numerics;

class Transform
{
    public Vector3 position;
    public Vector3 rotation;
    public Vector3 scale = Vector3.One;

    public Matrix4x4 objectToWorld
    {
        get
        {
            // TODO: convert to one matrix
            Matrix4x4 scl = new Matrix4x4 { M11 = scale.X, M22 = scale.Y, M33 = scale.Z, M44 = 1.0f };

            float sinX = MathF.Sin(rotation.X);
            float cosX = MathF.Cos(rotation.X);

            Matrix4x4 rotX = new Matrix4x4
            {
                M11 = 1.0f,
                M22 = cosX,
                M32 = -sinX,
                M23 = sinX,
                M33 = cosX,
                M44 = 1.0f
            };

            float sinY = MathF.Sin(rotation.Y);
            float cosY = MathF.Cos(rotation.Y);

            Matrix4x4 rotY = new Matrix4x4
            {
                M11 = cosY,
                M31 = sinY,
                M22 = 1.0f,
                M13 = -sinY,
                M33 = cosY,
                M44 = 1.0f
            };

            float sinZ = MathF.Sin(rotation.Z);
            float cosZ = MathF.Cos(rotation.Z);

            Matrix4x4 rotZ = new Matrix4x4
            {
                M11 = cosZ,
                M21 = -sinZ,
                M12 = sinZ,
                M22 = cosZ,
                M33 = 1.0f,
                M44 = 1.0f
            };

            Matrix4x4 result = rotZ.Mul(rotY.Mul(rotX.Mul(scl)));

            result.M41 = position.X;
            result.M42 = position.Y;
            result.M43 = position.Z;

            return result;
        }
    }
}

