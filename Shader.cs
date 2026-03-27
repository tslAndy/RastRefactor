abstract class Shader
{
    // data is saved in dictionary 
    // to save time, search is cached 
    // so dictionary search is used only one time 
    public abstract void CacheData(ShaderData data);
}

