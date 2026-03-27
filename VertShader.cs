using System.Numerics;

abstract class VertShader : Shader
{
    public abstract Vector4 GetVert(Vector3 vertIn);
}

class SimpleVertShader : VertShader
{
    private static readonly int ModelToWorldID = ShaderData.PropToID("modelToWorld");

    private Matrix4x4 modelToWorld;

    public override Vector4 GetVert(Vector3 vertIn)
    {
        return modelToWorld.Mul(vertIn.AsVec4());
    }

    public override void CacheData(ShaderData data)
    {
        modelToWorld = data.GetStruct<Matrix4x4>(ModelToWorldID);
    }
}
