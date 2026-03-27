using System.Numerics;
using Raylib_cs;

abstract class FragShader : Shader
{
    public abstract Color GetColor(Vector2 fragUV, Vector3 fragPos, Vector3 fragNorm);
}

class SimpleFragShader : FragShader
{
    private static readonly int MainTexID = ShaderData.PropToID("mainTex");

    private MyTexture mainTex;

    public override Color GetColor(Vector2 fragUV, Vector3 fragPos, Vector3 fragNorm)
    {
        int x = (int)MathF.Floor(fragUV.X * mainTex.width);
        int y = (int)MathF.Floor(fragUV.Y * mainTex.height);
        return mainTex[x, y];
        throw new NotImplementedException();
    }

    public override void CacheData(ShaderData data)
    {
        mainTex = data.GetObject<MyTexture>(MainTexID);
    }
}
