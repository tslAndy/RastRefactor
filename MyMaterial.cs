
class MyMaterial
{
    public VertShader vertShader;
    public FragShader fragShader;
    public ShaderData data;

    public MyMaterial(VertShader vertShader, FragShader fragShader)
    {
        this.vertShader = vertShader;
        this.fragShader = fragShader;

        this.data = new();
    }

    // because shaders can be used across several materials 
    // before using material, it's data should be imported to shaders
    public void ImportData()
    {
        vertShader.CacheData(data);
        fragShader.CacheData(data);
    }
}

