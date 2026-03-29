using System.Numerics;
using Raylib_cs;

class Rasterizer
{
    public MyTexture<Color> output;
    public List<GameObj> gameObjs;
    public List<Light> lights;
    public int scrWidth, scrHeight;

    private MyTexture<float> _zbuf;
    private Tiler _tiler;

    private static readonly int ModelToWorldID = ShaderData.PropToID("modelToWorld");
    private static readonly int LightsID = ShaderData.PropToID("lights");

    public Rasterizer(int scrWidth, int scrHeight)
    {
        this.scrWidth = scrWidth;
        this.scrHeight = scrHeight;
        this.gameObjs = new List<GameObj>();
        this.lights = new List<Light>();
        this.output = new MyTexture<Color>(scrWidth, scrHeight);
        this._zbuf = new MyTexture<float>(scrWidth, scrHeight);
        this._tiler = new Tiler(200, 200, 8);
    }

    public void Render(Camera cam)
    {
        output.Fill(Color.Black);
        _zbuf.Fill(float.MaxValue);

        cam.aspect = scrWidth / (float)scrHeight;
        Matrix4x4 worldToClip = cam.worldToClip;
        Matrix4x4 clipToViewport = new Matrix4x4 { M11 = 0.5f, M22 = 0.5f, M33 = 1.0f, M44 = 1.0f, M41 = 0.5f, M42 = 0.5f };

        Span<Fragment> full_pts = stackalloc Fragment[6];

        Span<Vector3> obbPoints = stackalloc Vector3[8];
        Span<Plane> frustPlanes = stackalloc Plane[6];
        cam.GetFrustumPlanes(frustPlanes);

        foreach (GameObj gameObj in gameObjs)
        {
            gameObj.GetOBB(obbPoints);
            if (!Helper.IsObbInFrust(obbPoints, frustPlanes))
                continue;

            MyMaterial material = gameObj.material;
            material.data.SetStruct<Matrix4x4>(ModelToWorldID, gameObj.transform.objectToWorld);
            material.ImportVertexData();

            VertShader vertShader = gameObj.material.vertShader;

            _tiler.Reset();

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
                    _tiler.AddTrig(pa, pb, pc);
                }
            }

            FragShader fragShader = gameObj.material.fragShader;
            material.data.SetObject<List<Light>>(LightsID, lights);
            material.ImportFragmentData();

            IReadOnlyList<Fragment> fragments;
            for (int j = 0; j < _tiler.levelsCount - 1; j++)
            {
                fragments = _tiler.GetLevel(j);
                Parallel.For(0, fragments.Count / 3, (ind, _) =>
                {
                    int k = ind * 3;
                    RenderFragments(fragments[k], fragments[k + 1], fragments[k + 2], fragShader);
                });
            }

            fragments = _tiler.GetLevel(_tiler.levelsCount - 1);
            for (int j = 0; j < fragments.Count; j += 3)
            {
                RenderFragments(fragments[j], fragments[j + 1], fragments[j + 2], fragShader);
            }
        }
    }

    private void RenderFragments(Fragment pa, Fragment pb, Fragment pc, FragShader fragShader)
    {
        Vector4 a = new Vector4(pa.fragClip.X * scrWidth, pa.fragClip.Y * scrHeight, pa.fragClip.Z, pa.fragClip.W);
        Vector4 b = new Vector4(pb.fragClip.X * scrWidth, pb.fragClip.Y * scrHeight, pb.fragClip.Z, pb.fragClip.W);
        Vector4 c = new Vector4(pc.fragClip.X * scrWidth, pc.fragClip.Y * scrHeight, pc.fragClip.Z, pc.fragClip.W);

        Vector2 at = a.AsVec2();
        Vector2 bt = b.AsVec2();
        Vector2 ct = c.AsVec2();

        Vector2 n1 = (bt - at).AsNorm();
        Vector2 n2 = (ct - bt).AsNorm();
        Vector2 n3 = (at - ct).AsNorm();

        Vector2 min = Vector2.Min(Vector2.Min(at, bt), ct);
        Vector2 max = Vector2.Max(Vector2.Max(at, bt), ct);

        float ist = 1.0f / (Vector2.Cross(ct - at, bt - at));

        int start_x = Math.Clamp((int)MathF.Floor(min.X), 0, scrWidth - 1);
        int start_y = Math.Clamp((int)MathF.Floor(min.Y), 0, scrHeight - 1);
        int end_x = Math.Clamp((int)MathF.Ceiling(max.X), 0, scrWidth);
        int end_y = Math.Clamp((int)MathF.Ceiling(max.Y), 0, scrHeight);

        for (int y = start_y; y < end_y; y++)
        {
            for (int x = start_x; x < end_x; x++)
            {
                Vector2 p = new Vector2(x, y);

                float s1 = Vector2.Dot(p - at, n1);
                float s2 = Vector2.Dot(p - bt, n2);
                float s3 = Vector2.Dot(p - ct, n3);

                if (s1 > 0 || s2 > 0 || s3 > 0)
                    continue;

                float sa = Vector2.Cross(ct - p, bt - p);
                float sb = Vector2.Cross(at - p, ct - p);
                float sc = Vector2.Cross(bt - p, at - p);

                float wa = sa * ist;
                float wb = sb * ist;
                float wc = sc * ist;

                float wa_s = wa * a.Z;
                float wb_s = wb * b.Z;
                float wc_s = wc * c.Z;

                float depth = 1.0f / (wa_s + wb_s + wc_s);

                if (_zbuf[x, y] < depth) // || depth < 0.0f || depth >= 1.0f
                    continue;

                _zbuf[x, y] = depth;

                float ta = wa * a.W;
                float tb = wb * b.W;
                float tc = wc * c.W;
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
}
