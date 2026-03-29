using Raylib_cs;

class MyTexture<T> where T : struct
{
    public int width, height;
    private T[] _colors;
    public T[] colors => _colors;

    private MyTexture(int width, int height, T[] colors)
    {
        this.width = width;
        this.height = height;
        this._colors = colors;
    }

    public MyTexture(int width, int height) : this(width, height, new T[width * height]) { }

    public ref T this[int x, int y] => ref _colors[y * width + x];
    public void Fill(T val) => Array.Fill(_colors, val);

    public static unsafe MyTexture<Color> Load(string path)
    {
        Image image = Raylib.LoadImage(path);
        int width = image.Width;
        int height = image.Height;

        Color[] colors = new Color[image.Width * image.Height];
        Color* imgdata = Raylib.LoadImageColors(image);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                colors[y * width + x] = imgdata[y * width + x];

        Raylib.UnloadImageColors(imgdata);
        Raylib.UnloadImage(image);

        return new MyTexture<Color>(width, height, colors);
    }
}

