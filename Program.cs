using System.Numerics;
using Raylib_cs;

class Program
{
    public static void Main()
    {
        const float DEG_2_RAD = 0.0174533f;
        const int WIDTH = 1200;
        const int HEIGHT = 800;

        Camera cam = new Camera(60.0f * DEG_2_RAD, 0.5f, 10.0f);
        Rasterizer rasterizer = new Rasterizer(WIDTH, HEIGHT);

        GameObj gameObj = GetGameObj("./Models/Box/");
        gameObj.transform.position = new Vector3(0.0f, 0.0f, 1.0f);
        Vector3 rotVel = new Vector3(10.0f, 20.0f, 30.0f) * DEG_2_RAD;

        rasterizer.gameObjs.Add(gameObj);

        Raylib.InitWindow(WIDTH, HEIGHT, "Hello World!");
        Texture2D texture = Raylib.LoadTexture("./Display.png");

        while (!Raylib.WindowShouldClose())
        {
            gameObj.transform.rotation += rotVel * Raylib.GetFrameTime();
            rasterizer.Render(cam);
            Raylib.UpdateTexture(texture, rasterizer.pixels);

            Raylib.BeginDrawing();
            Raylib.DrawTexture(texture, 0, 0, Color.White);
            Raylib.EndDrawing();
        }
    }

    /*
     * Note on shaders and materials 
     * 1. Same shaders can be used across different materials
     * if different materials use same shaders, there is no need 
     * to create separate instances of shaders for each material 
     *
     * 2. Same material can be used across different game objects,
     * same as with shaders, if different game objs use same material,
     * there is no need to create separate material instance
     * */

    private static VertShader vertShader = new SimpleVertShader();
    private static FragShader fragShader = new SimpleFragShader();

    private static GameObj GetGameObj(string dir)
    {
        Model model = Model.Load(Path.Combine(dir, "model.obj"));
        MyMaterial material = new MyMaterial(vertShader, fragShader);
        MyTexture mainTex = MyTexture.Load(Path.Combine(dir, "maintex.png"));
        material.data.SetObject<MyTexture>("mainTex", mainTex);
        return new GameObj(model, material);
    }
}




