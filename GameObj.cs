using System.Numerics;

class GameObj
{
    public Model model;
    public MyMaterial material;
    public Transform transform;

    private Vector3 min, max;

    public GameObj(Model model, MyMaterial material)
    {
        this.model = model;
        this.material = material;
        this.transform = new Transform();
        (this.min, this.max) = model.CalculateAABB();
    }

    public void GetOBB(Span<Vector3> points)
    {
        Matrix4x4 mat = transform.objectToWorld;
        points[0] = Vector4.Transform(new Vector4(min.X, min.Y, min.Z, 1.0f), mat).AsVec3();
        points[1] = Vector4.Transform(new Vector4(min.X, min.Y, max.Z, 1.0f), mat).AsVec3();
        points[2] = Vector4.Transform(new Vector4(max.X, min.Y, min.Z, 1.0f), mat).AsVec3();
        points[3] = Vector4.Transform(new Vector4(max.X, min.Y, max.Z, 1.0f), mat).AsVec3();
        points[4] = Vector4.Transform(new Vector4(min.X, max.Y, min.Z, 1.0f), mat).AsVec3();
        points[5] = Vector4.Transform(new Vector4(min.X, max.Y, max.Z, 1.0f), mat).AsVec3();
        points[6] = Vector4.Transform(new Vector4(max.X, max.Y, min.Z, 1.0f), mat).AsVec3();
        points[7] = Vector4.Transform(new Vector4(max.X, max.Y, max.Z, 1.0f), mat).AsVec3();
        // points[0] = mat.Mul(new Vector4(min.X, min.Y, min.Z, 1.0f)).AsVec3();
        // points[1] = mat.Mul(new Vector4(min.X, min.Y, max.Z, 1.0f)).AsVec3();
        // points[2] = mat.Mul(new Vector4(max.X, min.Y, min.Z, 1.0f)).AsVec3();
        // points[3] = mat.Mul(new Vector4(max.X, min.Y, max.Z, 1.0f)).AsVec3();
        // points[4] = mat.Mul(new Vector4(min.X, max.Y, min.Z, 1.0f)).AsVec3();
        // points[5] = mat.Mul(new Vector4(min.X, max.Y, max.Z, 1.0f)).AsVec3();
        // points[6] = mat.Mul(new Vector4(max.X, max.Y, min.Z, 1.0f)).AsVec3();
        // points[7] = mat.Mul(new Vector4(max.X, max.Y, max.Z, 1.0f)).AsVec3();
    }
}

