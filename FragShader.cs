using System.Numerics;
using Raylib_cs;

abstract class FragShader : Shader
{
    public abstract Color GetColor(Vector2 fragUV, Vector3 fragPos, Vector3 fragNorm);
}

class SimpleFragShader : FragShader
{
    private static readonly int MainTexID = ShaderData.PropToID("mainTex");
    private static readonly int LightsID = ShaderData.PropToID("lights");

    private MyTexture<Color> mainTex;
    private List<Light> lights;

    public override Color GetColor(Vector2 fragUV, Vector3 fragPos, Vector3 fragNorm)
    {
        Vector4 accum = Vector4.Zero;
        for (int i = 0; i < lights.Count; i++)
        {
            Light light = lights[i];

            Vector3 delta = light.position - fragPos;
            if (Vector3.Dot(delta, fragNorm) < 0.0f)
                continue;

            float t = Vector3.Dot(Vector3.Normalize(delta), fragNorm);
            Vector4 local = light.color.AsVec4() * t;
            local.W = 1.0f;
            accum += local;
        }

        int x = (int)MathF.Floor(fragUV.X * mainTex.width);
        int y = (int)MathF.Floor(fragUV.Y * mainTex.height);

        Vector4 mainCol = mainTex[x, y].AsVec4();
        return (mainCol * accum).AsColor();
    }

    public override void CacheData(ShaderData data)
    {
        mainTex = data.GetObject<MyTexture<Color>>(MainTexID);
        lights = data.GetObject<List<Light>>(LightsID);
    }
}
