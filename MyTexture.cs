using Raylib_cs;

class MyTexture
{
    public int width, height;
    private Color[] _colors;

    private MyTexture(int width, int height, Color[] colors)
    {
        this.width = width;
        this.height = height;
        this._colors = colors;
    }

    public Color this[int x, int y] => _colors[y * width + x];

    public static unsafe MyTexture Load(string path)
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

        return new MyTexture(width, height, colors);
    }
}

