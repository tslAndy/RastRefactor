using System.Numerics;

class Camera
{
    public float vFov;
    public float near, far;
    public float aspect;

    public Transform trs = new();

    public Camera(float vFov, float near, float far)
    {
        this.vFov = vFov;
        this.near = near;
        this.far = far;
    }

    public Matrix4x4 worldToClip
    {
        get
        {
            if (!Matrix4x4.Invert(trs.objectToWorld, out Matrix4x4 worldToView))
                throw new Exception("Failed to invert camera transform matrix");

            float w = near * aspect * MathF.Tan(0.5f * vFov);
            float h = near * MathF.Tan(0.5f * vFov);
            Matrix4x4 viewToClip = new Matrix4x4
            {
                M11 = near / w,
                M22 = near / h,
                M33 = far / (far - near),
                M43 = -far * near / (far - near),
                M34 = 1.0f
            };

            return viewToClip.Mul(worldToView);
        }
    }
}

