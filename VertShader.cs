using System.Numerics;

abstract class VertShader : Shader
{
    public abstract Vector4 GetVert(Vector3 vertIn);
    public abstract Vector3 GetNorm(Vector3 normIn);
}

class SimpleVertShader : VertShader
{
    private static readonly int ModelToWorldID = ShaderData.PropToID("modelToWorld");

    private Matrix4x4 modelToWorld;

    public override Vector4 GetVert(Vector3 vertIn) => Vector4.Transform(vertIn.AsVec4(), modelToWorld);
    public override Vector3 GetNorm(Vector3 normIn) => Helper.MulDir(normIn.AsVec4(), modelToWorld).AsVec3();

    public override void CacheData(ShaderData data)
    {
        modelToWorld = data.GetStruct<Matrix4x4>(ModelToWorldID);
    }
}
