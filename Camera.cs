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

            return worldToView * viewToClip;
            // return viewToClip.Mul(worldToView);
        }
    }

    public void GetFrustumPlanes(Span<Plane> planes)
    {
        Matrix4x4 mat = trs.objectToWorld;

        float w = near * aspect * MathF.Tan(0.5f * vFov);
        float h = near * MathF.Tan(0.5f * vFov);

        Vector2 tu = Vector2.Normalize(new Vector2(near, h)).AsNorm();
        Vector2 tr = Vector2.Normalize(new Vector2(near, w)).AsNorm();

        Vector3 up = Helper.MulDir(new Vector4(0.0f, tu.Y, tu.X, 1.0f), mat).AsVec3();
        Vector3 down = Helper.MulDir(new Vector4(0.0f, -tu.Y, tu.X, 1.0f), mat).AsVec3();

        Vector3 right = Helper.MulDir(new Vector4(tr.Y, 0.0f, tr.X, 1.0f), mat).AsVec3();
        Vector3 left = Helper.MulDir(new Vector4(-tr.Y, 0.0f, tr.X, 1.0f), mat).AsVec3();

        Vector3 forw = Helper.MulDir(new Vector4(0.0f, 0.0f, 1.0f, 1.0f), mat).AsVec3();

        planes[0] = new Plane { pos = trs.position, norm = up };
        planes[1] = new Plane { pos = trs.position, norm = down };
        planes[2] = new Plane { pos = trs.position, norm = right };
        planes[3] = new Plane { pos = trs.position, norm = left };
        planes[4] = new Plane { pos = trs.position, norm = -forw };
        planes[5] = new Plane { pos = trs.position + forw * far, norm = forw };
    }
}

