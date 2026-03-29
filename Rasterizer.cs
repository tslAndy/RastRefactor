using System.Numerics;
using Raylib_cs;

class Rasterizer
{
    public MyTexture<Color> output;
    public List<GameObj> gameObjs;
    public List<Light> lights;
    public int scrWidth, scrHeight;

    private MyTexture<float> _zbuf;
    private Tiler<Fragment> _fragTiler;

    private MyTexture<float> _zcull;
    private Tiler<Vector4> _cullTiler;

    private static readonly int ModelToWorldID = ShaderData.PropToID("modelToWorld");
    private static readonly int LightsID = ShaderData.PropToID("lights");

    public int renderedObjects;

    public Rasterizer(int scrWidth, int scrHeight)
    {
        this.scrWidth = scrWidth;
        this.scrHeight = scrHeight;

        this.gameObjs = new List<GameObj>();
        this.lights = new List<Light>();

        this.output = new MyTexture<Color>(scrWidth, scrHeight);

        this._zbuf = new MyTexture<float>(scrWidth, scrHeight);
        this._fragTiler = new Tiler<Fragment>(200, 200, 8, (in frag) => frag.fragClip.AsVec2());

        this._zcull = new MyTexture<float>(1024, 1024, 4, (a, b, c, d) => Math.Max(Math.Max(a, b), Math.Max(c, d)));
        this._cullTiler = new Tiler<Vector4>(200, 200, 8, (in frag) => frag.AsVec2());
    }

    public void Render(Camera cam)
    {
        RenderOccluders(cam);

        output.Fill(Color.Black);
        _zbuf.Fill(float.MaxValue);

        cam.aspect = scrWidth / (float)scrHeight;
        Matrix4x4 worldToClip = cam.worldToClip;
        Matrix4x4 clipToViewport = new Matrix4x4 { M11 = 0.5f, M22 = 0.5f, M33 = 1.0f, M44 = 1.0f, M41 = 0.5f, M42 = 0.5f };
        Matrix4x4 worldToViewport = worldToClip * clipToViewport;

        Span<Fragment> full_pts = stackalloc Fragment[6];

        Span<Vector3> obbPoints = stackalloc Vector3[8];
        Span<Plane> frustPlanes = stackalloc Plane[6];
        cam.GetFrustumPlanes(frustPlanes);

        renderedObjects = 0;
        foreach (GameObj gameObj in gameObjs)
        {
            gameObj.GetOBB(obbPoints);
            if (!Helper.IsObbInFrust(obbPoints, frustPlanes))
                continue;

            if (IsOccluded(obbPoints, worldToViewport))
                continue;

            renderedObjects++;

            MyMaterial material = gameObj.material;
            material.data.SetStruct<Matrix4x4>(ModelToWorldID, gameObj.transform.objectToWorld);
            material.ImportVertexData();

            VertShader vertShader = gameObj.material.vertShader;

            _fragTiler.Reset();

            Model model = gameObj.model;
            for (int i = 0; i < model.points.Length; i += 3)
            {
                Point point_a = model.points[i];
                Point point_b = model.points[i + 1];
                Point point_c = model.points[i + 2];

                Vector4 vert_a = vertShader.GetVert(model.vertices[point_a.vertId]);
                Vector4 vert_b = vertShader.GetVert(model.vertices[point_b.vertId]);
                Vector4 vert_c = vertShader.GetVert(model.vertices[point_c.vertId]);

                Vector4 clip_a = Vector4.Transform(vert_a, worldToClip);
                Vector4 clip_b = Vector4.Transform(vert_b, worldToClip);
                Vector4 clip_c = Vector4.Transform(vert_c, worldToClip);

                // BACKFACE CULLING
                if (Vector2.Cross((clip_b - clip_a).AsVec2(), (clip_c - clip_b).AsVec2()) > 0.1f)
                    continue;

                Vector2 uv_a = model.uvs[point_a.uvId];
                Vector2 uv_b = model.uvs[point_b.uvId];
                Vector2 uv_c = model.uvs[point_c.uvId];

                Vector3 norm_a = vertShader.GetNorm(model.normals[point_a.normId]);
                Vector3 norm_b = vertShader.GetNorm(model.normals[point_b.normId]);
                Vector3 norm_c = vertShader.GetNorm(model.normals[point_c.normId]);

                float lerp_1, lerp_2;
                int lerp_count;

                int pts_ind = 0;

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_a, clip_b);
                if (lerp_count > 0)
                {
                    full_pts[pts_ind++] = new Fragment
                    {
                        fragClip = Vector4.Lerp(clip_a, clip_b, lerp_1),
                        uv = Vector2.Lerp(uv_a, uv_b, lerp_1),
                        fragNorm = Vector3.Lerp(norm_a, norm_b, lerp_1),
                        fragPos = Vector3.Lerp(vert_a.AsVec3(), vert_b.AsVec3(), lerp_1)
                    };
                }
                if (lerp_count > 1)
                {
                    full_pts[pts_ind++] = new Fragment
                    {
                        fragClip = Vector4.Lerp(clip_a, clip_b, lerp_2),
                        uv = Vector2.Lerp(uv_a, uv_b, lerp_2),
                        fragNorm = Vector3.Lerp(norm_a, norm_b, lerp_2),
                        fragPos = Vector3.Lerp(vert_a.AsVec3(), vert_b.AsVec3(), lerp_2)
                    };
                }

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_b, clip_c);
                if (lerp_count > 0)
                {
                    full_pts[pts_ind++] = new Fragment
                    {
                        fragClip = Vector4.Lerp(clip_b, clip_c, lerp_1),
                        uv = Vector2.Lerp(uv_b, uv_c, lerp_1),
                        fragNorm = Vector3.Lerp(norm_b, norm_c, lerp_1),
                        fragPos = Vector3.Lerp(vert_b.AsVec3(), vert_c.AsVec3(), lerp_1)
                    };
                }
                if (lerp_count > 1)
                {
                    full_pts[pts_ind++] = new Fragment
                    {
                        fragClip = Vector4.Lerp(clip_b, clip_c, lerp_2),
                        uv = Vector2.Lerp(uv_b, uv_c, lerp_2),
                        fragNorm = Vector3.Lerp(norm_b, norm_c, lerp_2),
                        fragPos = Vector3.Lerp(vert_b.AsVec3(), vert_c.AsVec3(), lerp_2)
                    };
                }

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_c, clip_a);
                if (lerp_count > 0)
                {
                    full_pts[pts_ind++] = new Fragment
                    {
                        fragClip = Vector4.Lerp(clip_c, clip_a, lerp_1),
                        uv = Vector2.Lerp(uv_c, uv_a, lerp_1),
                        fragNorm = Vector3.Lerp(norm_c, norm_a, lerp_1),
                        fragPos = Vector3.Lerp(vert_c.AsVec3(), vert_a.AsVec3(), lerp_1)
                    };
                }
                if (lerp_count > 1)
                {
                    full_pts[pts_ind++] = new Fragment
                    {
                        fragClip = Vector4.Lerp(clip_c, clip_a, lerp_2),
                        uv = Vector2.Lerp(uv_c, uv_a, lerp_2),
                        fragNorm = Vector3.Lerp(norm_c, norm_a, lerp_2),
                        fragPos = Vector3.Lerp(vert_c.AsVec3(), vert_a.AsVec3(), lerp_2)
                    };
                }

                if (pts_ind < 2)
                    continue;

                for (int j = 0; j < pts_ind; j++)
                {
                    Vector4 clip = Vector4.Transform(full_pts[j].fragClip, clipToViewport);
                    float iw = 1.0f / clip.W;
                    full_pts[j].fragClip = new Vector4(clip.X * iw, clip.Y * iw, 1.0f / (clip.Z * iw), iw);
                }

                for (int j = 1; j < pts_ind - 1; j++)
                {
                    Fragment pa = full_pts[0];
                    Fragment pb = full_pts[j];
                    Fragment pc = full_pts[j + 1];
                    _fragTiler.AddTrig(pa, pb, pc);
                }
            }

            FragShader fragShader = gameObj.material.fragShader;
            material.data.SetObject<List<Light>>(LightsID, lights);
            material.ImportFragmentData();

            IReadOnlyList<Fragment> fragments;
            for (int j = 0; j < _fragTiler.levelsCount - 1; j++)
            {
                fragments = _fragTiler.GetLevel(j);
                Parallel.For(0, fragments.Count / 3, (ind, _) =>
                {
                    int k = ind * 3;
                    RenderFragments(fragments[k], fragments[k + 1], fragments[k + 2], fragShader);
                });
            }

            fragments = _fragTiler.GetLevel(_fragTiler.levelsCount - 1);
            for (int j = 0; j < fragments.Count; j += 3)
            {
                RenderFragments(fragments[j], fragments[j + 1], fragments[j + 2], fragShader);
            }
        }
    }

    private void RenderFragments(Fragment pa, Fragment pb, Fragment pc, FragShader fragShader)
    {
        TrigIterator iter = new TrigIterator(pa.fragClip, pb.fragClip, pc.fragClip, output.width, output.height);

        for (int y = iter.start_y; y < iter.end_y; y++)
        {
            for (int x = iter.start_x; x < iter.end_x; x++)
            {
                (bool inTrig, Vector3 weights) = iter.SampleWeights(x, y);

                if (!inTrig)
                    continue;

                (float wa, float wb, float wc) = (weights.X, weights.Y, weights.Z);
                float wa_s = wa * pa.fragClip.Z;
                float wb_s = wb * pb.fragClip.Z;
                float wc_s = wc * pc.fragClip.Z;

                float depth = 1.0f / (wa_s + wb_s + wc_s);

                if (_zbuf[x, y] < depth) // || depth < 0.0f || depth >= 1.0f
                    continue;

                _zbuf[x, y] = depth;

                float ta = wa * pa.fragClip.W;
                float tb = wb * pb.fragClip.W;
                float tc = wc * pc.fragClip.W;
                float it = 1.0f / (ta + tb + tc);

                Vector2 uv = (ta * pa.uv + tb * pb.uv + tc * pc.uv) * it;
                uv.X = Math.Clamp(uv.X, 0.0f, 0.999f);
                uv.Y = Math.Clamp(uv.Y, 0.0f, 0.999f);

                Vector3 fragPos = (ta * pa.fragPos + tb * pb.fragPos + tc * pc.fragPos) * it;
                Vector3 fragNorm = (ta * pa.fragNorm + tb * pb.fragNorm + tc * pc.fragNorm) * it;

                output[x, y] = fragShader.GetColor(uv, fragPos, fragNorm);
            }
        }
    }

    private void RenderOccluders(Camera cam)
    {
        _zcull.Fill(float.MaxValue);

        cam.aspect = scrWidth / (float)scrHeight;
        Matrix4x4 worldToClip = cam.worldToClip;
        Matrix4x4 clipToViewport = new Matrix4x4 { M11 = 0.5f, M22 = 0.5f, M33 = 1.0f, M44 = 1.0f, M41 = 0.5f, M42 = 0.5f };

        Span<Vector4> full_pts = stackalloc Vector4[6];

        Span<Vector3> obbPoints = stackalloc Vector3[8];
        Span<Plane> frustPlanes = stackalloc Plane[6];
        cam.GetFrustumPlanes(frustPlanes);

        foreach (GameObj gameObj in gameObjs)
        {
            if (!gameObj.isOccluder)
                continue;

            gameObj.GetOBB(obbPoints);
            if (!Helper.IsObbInFrust(obbPoints, frustPlanes))
                continue;

            MyMaterial material = gameObj.material;
            material.data.SetStruct<Matrix4x4>(ModelToWorldID, gameObj.transform.objectToWorld);
            material.ImportVertexData();

            VertShader vertShader = gameObj.material.vertShader;

            _cullTiler.Reset();

            Model model = gameObj.model;
            for (int i = 0; i < model.points.Length; i += 3)
            {
                Point point_a = model.points[i];
                Point point_b = model.points[i + 1];
                Point point_c = model.points[i + 2];

                Vector4 vert_a = vertShader.GetVert(model.vertices[point_a.vertId]);
                Vector4 vert_b = vertShader.GetVert(model.vertices[point_b.vertId]);
                Vector4 vert_c = vertShader.GetVert(model.vertices[point_c.vertId]);

                Vector4 clip_a = Vector4.Transform(vert_a, worldToClip);
                Vector4 clip_b = Vector4.Transform(vert_b, worldToClip);
                Vector4 clip_c = Vector4.Transform(vert_c, worldToClip);

                // BACKFACE CULLING
                if (Vector2.Cross((clip_b - clip_a).AsVec2(), (clip_c - clip_b).AsVec2()) > 0.1f)
                    continue;

                float lerp_1, lerp_2;
                int lerp_count;

                int pts_ind = 0;

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_a, clip_b);
                if (lerp_count > 0)
                    full_pts[pts_ind++] = Vector4.Lerp(clip_a, clip_b, lerp_1);
                if (lerp_count > 1)
                    full_pts[pts_ind++] = Vector4.Lerp(clip_a, clip_b, lerp_2);

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_b, clip_c);
                if (lerp_count > 0)
                    full_pts[pts_ind++] = Vector4.Lerp(clip_b, clip_c, lerp_1);
                if (lerp_count > 1)
                    full_pts[pts_ind++] = Vector4.Lerp(clip_b, clip_c, lerp_2);

                (lerp_1, lerp_2, lerp_count) = Helper.ClampEdge(clip_c, clip_a);
                if (lerp_count > 0)
                    full_pts[pts_ind++] = Vector4.Lerp(clip_c, clip_a, lerp_1);
                if (lerp_count > 1)
                    full_pts[pts_ind++] = Vector4.Lerp(clip_c, clip_a, lerp_2);

                if (pts_ind < 2)
                    continue;

                for (int j = 0; j < pts_ind; j++)
                {
                    Vector4 clip = Vector4.Transform(full_pts[j], clipToViewport);
                    float iw = 1.0f / clip.W;
                    full_pts[j] = new Vector4(clip.X * iw, clip.Y * iw, 1.0f / (clip.Z * iw), iw);
                }

                for (int j = 1; j < pts_ind - 1; j++)
                {
                    Vector4 pa = full_pts[0];
                    Vector4 pb = full_pts[j];
                    Vector4 pc = full_pts[j + 1];
                    _cullTiler.AddTrig(pa, pb, pc);
                }
            }

            IReadOnlyList<Vector4> fragments;
            for (int j = 0; j < _cullTiler.levelsCount - 1; j++)
            {
                fragments = _cullTiler.GetLevel(j);
                Parallel.For(0, fragments.Count / 3, (ind, _) =>
                {
                    int k = ind * 3;
                    RenderFragments(fragments[k], fragments[k + 1], fragments[k + 2]);
                });
            }

            fragments = _cullTiler.GetLevel(_cullTiler.levelsCount - 1);
            for (int j = 0; j < fragments.Count; j += 3)
            {
                RenderFragments(fragments[j], fragments[j + 1], fragments[j + 2]);
            }
        }

        _zcull.UpdateMipMaps();
    }

    private void RenderFragments(Vector4 pa, Vector4 pb, Vector4 pc)
    {
        TrigIterator iter = new TrigIterator(pa, pb, pc, _zcull.width, _zcull.height);

        for (int y = iter.start_y; y < iter.end_y; y++)
        {
            for (int x = iter.start_x; x < iter.end_x; x++)
            {
                Vector2 p = new Vector2(x, y);
                (bool inTrig, Vector3 weights) = iter.SampleWeights(x, y);
                if (!inTrig)
                    continue;

                (float wa, float wb, float wc) = (weights.X, weights.Y, weights.Z);
                float wa_s = wa * pa.Z;
                float wb_s = wb * pb.Z;
                float wc_s = wc * pc.Z;

                float depth = 1.0f / (wa_s + wb_s + wc_s);

                if (_zcull[x, y] < depth)
                    continue;

                _zcull[x, y] = depth;
            }
        }
    }

    // WARNING: помнить про обратный порядок умножения матриц
    // worldToClip * clipToViewport 
    private bool IsOccluded(Span<Vector3> obbPoints, Matrix4x4 worldToViewport)
    {
        Span<Vector4> transformed = stackalloc Vector4[obbPoints.Length];
        for (int i = 0; i < obbPoints.Length; i++)
        {
            Vector4 clip = Vector4.Transform(obbPoints[i].AsVec4(), worldToViewport);
            float iw = 1.0f / clip.W;
            transformed[i] = new Vector4(clip.X * iw, clip.Y * iw, 1.0f / (clip.Z * iw), iw);
        }

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < transformed.Length; i++)
        {
            Vector2 point = transformed[i].AsVec2();
            min = Vector2.Min(point, min);
            max = Vector2.Max(point, max);
        }

        float area = Math.Clamp(1.0f - (max.X - min.X) * (max.Y - min.Y), 0.0f, 0.999f);
        int mipind = (int)(area * _zcull.mipcount);

        (int width, int height) = _zcull.GetMipRes(mipind);

        Span<int> trigs = stackalloc int[36]
        {
            4, 5, 7, 7, 5, 6, 1, 0, 2, 2, 0, 3, 0, 4, 3, 3, 4, 7,
            3, 7, 2, 2, 7, 6, 2, 6, 1, 1, 6, 5, 1, 5, 0, 0, 5, 4
        };

        for (int i = 0; i < trigs.Length; i += 3)
        {
            Vector4 pa = transformed[trigs[i]];
            Vector4 pb = transformed[trigs[i + 1]];
            Vector4 pc = transformed[trigs[i + 2]];

            // BACKFACE CULLING
            if (Vector2.Cross((pb - pa).AsVec2(), (pc - pb).AsVec2()) > 0.1f)
                continue;

            TrigIterator iter = new TrigIterator(pa, pb, pc, width, height);
            for (int y = iter.start_y; y < iter.end_y; y++)
            {
                for (int x = iter.start_x; x < iter.end_x; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    (bool inTrig, Vector3 weights) = iter.SampleWeights(x, y);
                    if (!inTrig)
                        continue;

                    (float wa, float wb, float wc) = (weights.X, weights.Y, weights.Z);
                    float wa_s = wa * pa.Z;
                    float wb_s = wb * pb.Z;
                    float wc_s = wc * pc.Z;

                    float depth = 1.0f / (wa_s + wb_s + wc_s);
                    if (depth < _zcull[x, y, mipind])
                        return false;
                }
            }
        }
        return true;
    }
}
