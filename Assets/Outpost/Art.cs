using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

public partial class Outpost
{
    public GameObject[] actors;
    public AnimationClip[] clips;
    public Sprite crate, pad, grass, crack;
    class View
    {
        public GameObject body;
        public SpriteRenderer[] parts;
        public int type;
        public Color tint = Color.clear;
        public GameObject muzzle;
        public float sampled = -1;
    }
    readonly Stack<View>[] pools = { new Stack<View>(), new Stack<View>(), new Stack<View>() };
    View hero;
    class Spark
    {
        public Vector2 p, v; public Color color; public float life;
    }
    List<Spark> fx = new List<Spark>();
    static Color Hex(string s)
    {
        ColorUtility.TryParseHtmlString("#" + s, out var c);
        return c;
    }
    static readonly Color purple = Hex("FF86CE"), gold = Hex("FFCB59"), mint = Hex("5CF6CF"), red = Hex("FF564E"), ink = Hex("101E29"), paper = Hex("F4F4E9"), muted = Hex("ABC0C5");
    static Color ItemColor(Goods g) => g.icon == "chip" ? mint : g.icon == "vial" ? Hex("D69AFF") : gold;
    Sprite pixel, dot, ring;
    List<SpriteRenderer> marks = new List<SpriteRenderer>();
    int used;
    Sprite Shape(float inner)
    {
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++)
            {
                float r = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                t.SetPixel(x, y, inner < 0 || r < 31.5f && r >= inner ? Color.white : Color.clear);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);
    }
    SpriteRenderer Stamp(Sprite sprite, Vector2 pos, float x, float y, Color color, int order, float angle = 0, bool permanent = false)
    {
        SpriteRenderer sr;
        if (permanent || used >= marks.Count)
        {
            sr = new GameObject(permanent ? "Terrain" : "Marker").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform);
            if (!permanent)
                marks.Add(sr);
        }
        else
            sr = marks[used];
        if (!permanent)
            used++;
        sr.enabled = true;
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        sr.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
        sr.transform.localScale = new Vector3(x / sprite.bounds.size.x, y / sprite.bounds.size.y, 1);
        return sr;
    }
    void SetupArt()
    {
        pixel = Shape(-1);
        dot = Shape(0);
        ring = Shape(28);
        cam.backgroundColor = Hex("13212B");
        var rng = new System.Random(42);
        for (int i = 0; i < Field.N; i++)
        {
            var p = Field.Point(i);
            if (map.wall[i])
            {
                Stamp(pixel, p - Vector2.up * .1f, 1.03f, 1.12f, Hex("17252C"), -80, 0, true);
                Stamp(crate, p, 1.26f, 1.11f, new Color(.9f, .84f, .71f), -79, 0, true);
            }
            else
            {
                float value = (float)rng.NextDouble() * .042f;
                Stamp(pixel, p, 1.002f, 1.002f, new Color(.23f + value, .31f + value, .32f + value), -100, 0, true);
                if (rng.Next(12) == 0)
                    Stamp(rng.Next(2) == 1 ? grass : crack, p, 1, .75f, new Color(1, 1, 1, .55f), -91, 90 * rng.Next(4), true);
            }
        }
        Stamp(pad, Vector2.zero, 7, 7, new Color(1, 1, 1, .48f), -95, 0, true);
        hero = Acquire(0);
        font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 24);
    }
    // Capture each pose once for crowded trials. Simulation stays at 60 Hz.
    const int Frames = 10;
    Sprite[] atlas;
    void CacheCrowd()
    {
        if (atlas != null)
            return;
        const int side = 160;
        var target = RenderTexture.GetTemporary(side, side, 24, RenderTextureFormat.ARGB32);
        var sheet = new Texture2D(side * Frames, side * 6, TextureFormat.RGBA32, false);
        var cameraObject = new GameObject("Pose cache");
        var bake = cameraObject.AddComponent<Camera>();
        bake.enabled = false;
        bake.orthographic = true;
        bake.orthographicSize = 1.35f;
        bake.clearFlags = CameraClearFlags.SolidColor;
        bake.backgroundColor = Color.clear;
        bake.targetTexture = target;
        var origin = new Vector2(100, 100);
        cameraObject.transform.position = new Vector3(100, 100, -10);
        var previous = RenderTexture.active;
        atlas = new Sprite[6 * Frames];
        for (int kind = 1; kind <= 2; kind++)
        {
            var actor = Acquire(kind);
            for (int action = 0; action < 3; action++)
            {
                int row = (kind - 1) * 3 + action;
                var clip = clips[kind * 5 + action];
                for (int f = 0; f < Frames; f++)
                {
                    actor.sampled = -1;
                    Pose(actor, origin, Vector2.right, action, clip.length * f / Frames, Color.white);
                    bake.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, side, side), side * f, side * row, false);
                }
            }
            actor.body.SetActive(false);
            pools[kind].Push(actor);
        }
        RenderTexture.active = previous;
        bake.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Destroy(cameraObject);
        sheet.Apply(false, true);
        for (int i = 0; i < atlas.Length; i++)
            atlas[i] = Sprite.Create(sheet, new Rect(i % Frames * side, i / Frames * side, side, side), Vector2.one * .5f, side / 2.7f, 0, SpriteMeshType.FullRect);
    }
    View Acquire(int type)
    {
        if (pools[type].Count > 0)
        {
            var v = pools[type].Pop();
            v.body.SetActive(true);
            v.sampled = -1;
            return v;
        }
        var go = Instantiate(actors[type]);
        foreach (var a in go.GetComponentsInChildren<Animator>(true))
            a.enabled = false;
        var group = go.GetComponent<SortingGroup>() ?? go.AddComponent<SortingGroup>();
        group.sortingOrder = type == 0 ? 10 : 1;
        var vNew = new View { body = go, type = type, parts = go.GetComponentsInChildren<SpriteRenderer>(true) };
        foreach (var part in vNew.parts)
            if (part.name == "weapon_huoqiang_huoguang")
                vNew.muzzle = part.gameObject;
        return vNew;
    }
    void Release(Mob m)
    {
        if (m.view == null)
            return;
        m.view.body.SetActive(false);
        pools[m.kind].Push(m.view);
        m.view = null;
    }
    static float Angle(Vector2 dir) => Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
    void Pose(View v, Vector2 pos, Vector2 face, int state, float age, Color tint)
    {
        if (v.type == 0 || clock - v.sampled >= .065f || v.sampled < 0)
        {
            var clip = clips[v.type * 5 + state];
            clip.SampleAnimation(v.body, state >= 2 ? Mathf.Min(clip.length, age) : age % clip.length);
            v.sampled = clock;
        }
        if (v.muzzle)
            v.muzzle.SetActive(state == 2 && age < .065f);
        v.body.transform.SetPositionAndRotation(pos - face * (v.type == 0 ? .26f : .09f), Quaternion.Euler(0, 0, Angle(face)));
        v.body.transform.localScale = Vector3.one * (v.type == 0 ? 1f : .62f);
        if (v.tint != tint)
        {
            foreach (var part in v.parts)
                part.color = tint;
            v.tint = tint;
        }
    }
    void Burst(Vector2 p, Color c, int n)
    {
        for (int i = 0; i < n; i++)
            fx.Add(new Spark { p = p, v = Random.insideUnitCircle * 5, color = c, life = Random.Range(.08f, .23f) });
    }
    void Icon(Vector2 p, Goods item)
    {
        var c = ItemColor(item);
        Stamp(dot, p, .68f, .68f, ink, 14);
        Stamp(ring, p, .67f, .67f, c, 15);
        if (item.icon == "chip")
            Stamp(pixel, p, .26f, .26f, c, 16, 45);
        else if (item.icon == "card")
        {
            Stamp(pixel, p, .39f, .27f, c, 16);
            Stamp(pixel, p, .4f, .06f, ink, 17);
        }
        else
        {
            Stamp(pixel, p, .13f, .4f, c, 16);
            Stamp(pixel, p, .4f, .13f, c, 16);
        }
    }
    void RenderGame(float dt)
    {
        used = 0;
        float h = cam.orthographicSize = Mathf.Min(cfg.zoom, 22 / cam.aspect), w = h * cam.aspect;
        if (mode == Mode.Home)
            center = new Vector2(-4, 0);
        if (mode == Mode.Play && !bag)
        {
            center = Vector2.Lerp(center, player, 1 - Mathf.Exp(-cfg.follow * dt));
            shake = Mathf.MoveTowards(shake, 0, dt * .75f);
        }
        cam.transform.position = new Vector3(Mathf.Clamp(center.x, w - 24, 23 - w) + shake * Mathf.Sin(clock * 96), Mathf.Clamp(center.y, h - 18, 17 - h) + shake * Mathf.Cos(clock * 121), -10);
        Vector2 eye = cam.transform.position;
        bool Visible(Vector2 p) => Mathf.Abs(p.x - eye.x) < w + 1.2f && Mathf.Abs(p.y - eye.y) < h + 1.2f;
        Stamp(ring, player, 1.28f, 1.28f, rolling ? paper : mint, -3);
        int state = hp <= 0 ? 4 : rolling ? 3 : shotAge < .15f ? 2 : velocity.sqrMagnitude > .1f ? 1 : 0;
        Pose(hero, player, rolling ? rollDir : aim, state, state == 4 ? ending : state == 3 ? rollTime / cfg.rollDuration * clips[3].length : state == 2 ? shotAge : clock, grace > cfg.hitGrace - cfg.flash ? red : Color.white);
        foreach (var m in mobs)
        {
            if (!Visible(m.p))
            {
                Release(m);
                continue;
            }
            if (stress == 0)
                m.view ??= Acquire(m.kind);
            bool ranged = m.kind == 2;
            Color c = ranged ? purple : red;
            if (ranged)
                Stamp(ring, m.p, 1.11f, 1.11f, purple, -4);
            Stamp(dot, m.p, .96f, .91f, new Color(0, 0, 0, .29f), -5);
            if (m.wind > 0)
            {
                float length = ranged ? 7 : 1.35f;
                Stamp(pixel, m.p + m.face * length * .5f, length, ranged ? .045f : .32f, new Color(1, .22f, .14f, .61f), 3, Angle(m.face));
                float size = .9f + m.wind;
                Stamp(ring, m.p, size, size, c, 4);
            }
            int action = m.wind > 0 ? 2 : m.move.sqrMagnitude > .1f ? 1 : 0;
            float age = m.wind > 0 ? (ranged ? .66f : .38f) - m.wind : m.age;
            Color tint = m.flash > 0 ? red : Color.white;
            if (stress == 0)
                Pose(m.view, m.p, m.face, action, age, tint);
            else
            {
                float phase = age / clips[m.kind * 5 + action].length;
                int idx = action == 2 ? Mathf.Min(Frames - 1, (int)(phase * Frames)) : (int)(phase * Frames) % Frames;
                var sprite = atlas[((m.kind - 1) * 3 + action) * Frames + idx];
                Stamp(sprite, m.p, 2.7f, 2.7f, tint, 1, Angle(m.face));
            }
        }
        foreach (var l in loot)
            if (Visible(l.p))
                Icon(l.p + Vector2.up * (.06f * Mathf.Sin(clock * 4)), l.item);
        foreach (var b in bolts)
            if (Visible(b.p))
            {
                Stamp(dot, b.p, b.hostile ? .39f : .52f, b.hostile ? .39f : .13f, b.hostile ? red : gold, 22, Angle(b.v));
                Stamp(dot, b.p, .14f, .12f, paper, 23);
            }
        foreach (var f in fx)
            Stamp(pixel, f.p, f.life, .052f, f.color, 25, Angle(f.v));
        for (int i = used; i < marks.Count; i++)
            marks[i].enabled = false;
    }
}
