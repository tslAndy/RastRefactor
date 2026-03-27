class ShaderData
{
    private readonly Dictionary<(Type, int), object> _data = new();
    private static readonly Dictionary<string, int> _hashes = new();

    public void SetStruct<T>(int key, T val) where T : struct
    {
        (Type, int) tkey = (typeof(StructObj<T>), key);
        if (_data.TryGetValue(tkey, out object? obj))
            ((StructObj<T>)obj).val = val;
        else
            _data[tkey] = new StructObj<T>(val);
    }

    public T GetStruct<T>(int key) where T : struct
    {
        (Type, int) tkey = (typeof(StructObj<T>), key);
        if (_data.TryGetValue(tkey, out object? obj))
            return ((StructObj<T>)obj).val;
        throw new Exception("Key does not exist");
    }

    public void SetObject<T>(int key, T val) where T : class
    {
        (Type, int) tkey = (typeof(T), key);
        _data[tkey] = val;
    }

    public T GetObject<T>(int key) where T : class
    {
        (Type, int) tkey = (typeof(T), key);
        if (_data.TryGetValue(tkey, out object? obj))
            return (T)obj;
        throw new Exception("Key does not exist");
    }

    public void SetStruct<T>(string skey, T val) where T : struct => SetStruct<T>(PropToID(skey), val);
    public T GetStruct<T>(string skey) where T : struct => GetStruct<T>(PropToID(skey));

    public void SetObject<T>(string skey, T val) where T : class => SetObject<T>(PropToID(skey), val);
    public T GetObject<T>(string skey) where T : class => GetObject<T>(PropToID(skey));

    public static int PropToID(string skey)
    {
        if (_hashes.TryGetValue(skey, out int hash))
            return hash;

        // additional dictionary for avoiding hash collisions
        hash = _hashes.Count;
        _hashes[skey] = hash;
        return hash;
    }

    private class StructObj<T> where T : struct
    {
        public T val;
        public StructObj(T val) => this.val = val;
    }
}

