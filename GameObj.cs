class GameObj
{
    public Model model;
    public MyMaterial material;
    public Transform transform;

    public GameObj(Model model, MyMaterial material)
    {
        this.model = model;
        this.material = material;
        this.transform = new Transform();
    }
}

