using System.Numerics;

class Transform
{
    // TODO: vector properties and two matrices, one full and one for rotation

    public Vector3 position;
    public Vector3 rotation;
    public Vector3 scale = Vector3.One;


    public Vector3 right
    {
        get
        {
            Matrix4x4 rot = rotMatrix;
            return new Vector3(rot.M11, rot.M12, rot.M13);
        }
    }

    public Vector3 up
    {
        get
        {
            Matrix4x4 rot = rotMatrix;
            return new Vector3(rot.M21, rot.M22, rot.M23);
        }
    }

    public Vector3 forward
    {
        get
        {
            Matrix4x4 rot = rotMatrix;
            return new Vector3(rot.M31, rot.M32, rot.M33);
        }
    }

    private Matrix4x4 rotMatrix
    {
        get
        {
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

            return rotZ * rotY * rotX;
        }
    }

    public Matrix4x4 objectToWorld
    {
        get
        {
            Matrix4x4 scl = new Matrix4x4 { M11 = scale.X, M22 = scale.Y, M33 = scale.Z, M44 = 1.0f };
            Matrix4x4 result = rotMatrix.Mul(scl);
            result.M41 = position.X;
            result.M42 = position.Y;
            result.M43 = position.Z;
            return result;
        }
    }
}

