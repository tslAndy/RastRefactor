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
        cam.trs.position.Z = -5.0f;

        Rasterizer rasterizer = new Rasterizer(WIDTH, HEIGHT);

        rasterizer.lights.Add(new Light
        {
            position = new Vector3(0.0f, 5.0f, 8.0f),
            color = Color.White,
            intensity = 0.8f
        });

        rasterizer.lights.Add(new Light
        {
            position = new Vector3(0.0f, -5.0f, -8.0f),
            color = Color.White,
            intensity = 0.8f
        });

        GameObj monkeyA = GetGameObj("./Models/Monkey/");
        monkeyA.transform.position = new Vector3(0.0f, 0.0f, 2.0f);
        monkeyA.transform.rotation.Y = DEG_2_RAD * 180.0f;
        monkeyA.transform.rotation.Z = DEG_2_RAD * 180.0f;

        GameObj monkeyB = GetGameObj("./Models/Monkey/");
        monkeyB.transform.position = new Vector3(0.0f, 0.0f, -2.0f);
        monkeyB.transform.rotation.Y = DEG_2_RAD * 180.0f;
        monkeyB.transform.rotation.Z = DEG_2_RAD * 180.0f;

        rasterizer.gameObjs.Add(monkeyA);
        rasterizer.gameObjs.Add(monkeyB);

        GameObj planeA = GetGameObj("./Models/Plane/");
        planeA.isOccluder = true;
        planeA.transform.rotation.X = DEG_2_RAD * 270.0f;

        GameObj planeB = GetGameObj("./Models/Plane/");
        planeB.isOccluder = true;
        planeB.transform.rotation.X = DEG_2_RAD * 270.0f;
        planeB.transform.position.Z = -3.0f;

        rasterizer.gameObjs.Add(planeA);
        rasterizer.gameObjs.Add(planeB);

        Raylib.InitWindow(WIDTH, HEIGHT, "Hello World!");
        Texture2D texture = Raylib.LoadTexture("./Display.png");

        Raylib.DisableCursor();

        while (!Raylib.WindowShouldClose())
        {
            rasterizer.Render(cam);
            Raylib.UpdateTexture(texture, rasterizer.output.colors);

            Vector3 rotation = HandleRotation();
            Vector2 movement = HandleMovement();

            cam.trs.rotation += rotation;
            cam.trs.position += cam.trs.right * movement.X + cam.trs.forward * movement.Y;

            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.Black);
            Raylib.DrawTexture(texture, 0, 0, Color.White);
            Raylib.DrawFPS(20, 20);
            Raylib.DrawText(rasterizer.renderedObjects.ToString(), 20, 40, 20, Color.Red);
            Raylib.EndDrawing();
        }
    }

    private static Vector3 HandleRotation()
    {
        if (!Raylib.IsMouseButtonDown(MouseButton.Left))
            return Vector3.Zero;

        const float sensitivity = 0.01f * 4;
        Vector2 input = Raylib.GetMouseDelta();
        return new Vector3(0.0f, input.X, 0.0f) * sensitivity * Raylib.GetFrameTime();
    }

    private static Vector2 HandleMovement()
    {
        const float speed = 2.0f;

        float y = 0.0f;
        if (Raylib.IsKeyDown(KeyboardKey.W))
            y = 1.0f;
        else if (Raylib.IsKeyDown(KeyboardKey.S))
            y = -1.0f;

        float x = 0.0f;
        if (Raylib.IsKeyDown(KeyboardKey.A))
            x = -1.0f;
        else if (Raylib.IsKeyDown(KeyboardKey.D))
            x = 1.0f;

        Vector2 input = new Vector2(x, y);
        if (input.LengthSquared() < 0.0001f)
            return Vector2.Zero;

        return Vector2.Normalize(new Vector2(x, y)) * speed * Raylib.GetFrameTime();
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
        MyTexture<Color> mainTex = MyTexture<Color>.Load(Path.Combine(dir, "maintex.png"));
        material.data.SetObject<MyTexture<Color>>("mainTex", mainTex);
        return new GameObj(model, material);
    }
}




