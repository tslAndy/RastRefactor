using Raylib_cs;

class MyTexture<T> where T : struct
{
    public int width, height;
    private T[] _colors;
    public T[] colors => _colors;

    public int mipcount => _mipmaps?.Length ?? 0;
    private T[][] _mipmaps;
    private Func<T, T, T, T, T> _sampler;

    public MyTexture(int width, int height, int mipcount = 0, Func<T, T, T, T, T> sampler = null)
    {
        this.width = width;
        this.height = height;
        _colors = new T[width * height];

        if (mipcount == 0)
            return;

        _sampler = sampler;

        _mipmaps = new T[mipcount][];
        _mipmaps[0] = _colors;

        for (int i = 1; i < mipcount; i++)
        {
            int tw = width >> i;
            int th = height >> i;
            _mipmaps[i] = new T[tw * th];
        }
    }

    public ref T this[int x, int y] => ref _colors[y * width + x];
    public ref T this[int x, int y, int mip] => ref _mipmaps[mip][y * (width >> mip) + x];

    public void UpdateMipMaps()
    {
        for (int i = 1; i < _mipmaps.Length; i++)
        {
            T[] prev = _mipmaps[i - 1];
            T[] cur = _mipmaps[i];

            int wprev = width >> (i - 1);

            int wcur = width >> i;
            int hcur = height >> i;

            for (int y = 0; y < hcur; y++)
            {
                for (int x = 0; x < wcur; x++)
                {
                    int xprev = x << 1;
                    int yprev = y << 1;

                    T bot_left = prev[yprev * wprev + xprev];
                    T bot_right = prev[yprev * wprev + xprev + 1];
                    T top_left = prev[(yprev + 1) * wprev + xprev];
                    T top_right = prev[(yprev + 1) * wprev + xprev + 1];

                    T result = _sampler(bot_left, bot_right, top_left, top_right);
                    cur[y * wcur + x] = result;
                }
            }
        }
    }

    public (int, int) GetMipRes(int miplevel) => (width >> miplevel, height >> miplevel);

    public void Fill(T val) => Array.Fill(_colors, val);

    public static unsafe MyTexture<Color> Load(string path)
    {
        Image image = Raylib.LoadImage(path);
        int width = image.Width;
        int height = image.Height;

        MyTexture<Color> result = new MyTexture<Color>(width, height);

        Color* imgdata = Raylib.LoadImageColors(image);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                result[x, y] = imgdata[y * width + x];

        Raylib.UnloadImageColors(imgdata);
        Raylib.UnloadImage(image);

        return result;
    }
}

