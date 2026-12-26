using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class Outpost : MonoBehaviour
{
    [System.Serializable]
    public class Tuning
    {
        public float speed = 5.6f, accel = 58, brake = 76, rollSpeed = 14, rollDuration = .24f, rollCooldown = 1.15f;
        public float immuneStart = .02f, immuneEnd = .22f, hitGrace = .52f, shotPeriod = .145f, shotSpeed = 24;
        public float zoom = 6.2f, follow = 10, shake = .085f, flash = .12f, knockback = 3;
    }
    public Tuning cfg = new Tuning();
    enum Mode
    {
        Home, Play, Pause, End
    }
    Mode mode;
    bool bag, locked, won, rolling, fire, slow;
    Vector2 player, velocity, aim = Vector2.right, rollDir, input, center;
    float tap, clock, rollTime, cool, grace, shot, buffer, spawn, shake, toastTime, ending, shotAge, carry;
    string toast = "", error = "";
    int kills, hp = 100, stress, serial, tick, shots;
    const float Step = 1f / 60;
    const int Target = 30;
    Pack pack;
    Camera cam;
    Field map = new Field();
    class Mob
    {
        public Vector2 p, face, force, dir, move;
        public int kind, hp, index;
        public float cooldown, wind, flash, age;
        public Mob next;
        public View view;
    }
    class Bolt
    {
        public Vector2 p, v; public bool hostile; public float life;
    }
    class Loot
    {
        public Goods item; public int qty; public Vector2 p; public float retry;
    }
    readonly List<Mob> mobs = new List<Mob>();
    readonly List<Bolt> bolts = new List<Bolt>();
    readonly List<Loot> loot = new List<Loot>();
    readonly Mob[] heads = new Mob[Field.N];
    readonly int[] nearby = { 0, 1, -1, Field.W, -Field.W, Field.W + 1, Field.W - 1, 1 - Field.W, -1 - Field.W };
    void Start()
    {
        cam = Camera.main;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        SetupArt();
        try
        {
            SetupTest();
        }
        catch (System.Exception e) { error = "存档读取失败，已停止写入   " + e.Message; Debug.LogException(e); }
    }
    void OnDestroy()
    {
        pack?.Dispose();
        Cursor.visible = true;
    }
    void Begin(int n)
    {
        foreach (var m in mobs)
            Release(m);
        mobs.Clear();
        bolts.Clear();
        loot.Clear();
        fx.Clear();
        player = velocity = input = center = Vector2.zero;
        aim = Vector2.right;
        tap = clock = cool = grace = shot = buffer = shake = toastTime = ending = carry = 0;
        spawn = 1;
        shotAge = 1;
        rolling = won = bag = fire = false;
        locked = true;
        hp = 100;
        kills = serial = tick = shots = 0;
        stress = n;
        mode = Mode.Play;
        if (n > 0)
            CacheCrowd();
        for (int i = 0; i < (n == 0 ? 6 : n); i++)
            Spawn();
    }
    void Spawn()
    {
        int start = Random.Range(0, map.floor.Count);
        for (int i = 0; i < map.floor.Count; i++)
        {
            Vector2 p = Field.Point(map.floor[(start + i) % map.floor.Count]);
            float d = (p - player).sqrMagnitude;
            if (d < 25 || stress == 0 && d > 115)
                continue;
            bool free = true;
            foreach (var other in mobs)
                if ((p - other.p).sqrMagnitude < .85f)
                {
                    free = false;
                    break;
                }
            if (!free)
                continue;
            int kind = serial++ % 4 == 2 ? 2 : 1;
            mobs.Add(new Mob { p = p, kind = kind, hp = kind == 1 ? 3 : 2, index = serial, face = (player - p).normalized, cooldown = .55f });
            return;
        }
    }
    void OnApplicationFocus(bool focus)
    {
        if (!focus && mode == Mode.Play && test == "")
        {
            mode = Mode.Pause;
            locked = true;
            buffer = 0;
        }
    }
    void Update()
    {
        if (error != "")
            return;
        float dt = Time.unscaledDeltaTime;
        fps = Mathf.Lerp(fps, 1 / Mathf.Max(dt, .0001f), .07f);
        if (test == "")
        {
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab))
            {
                bag = !bag;
                locked = true;
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (bag)
                    bag = false;
                else if (mode == Mode.Play)
                    mode = Mode.Pause;
                else if (mode == Mode.Pause)
                    mode = Mode.Play;
                locked = true;
            }
            if (Input.GetKeyDown(KeyCode.F3))
                Application.targetFrameRate = Application.targetFrameRate == 120 ? 30 : Application.targetFrameRate == 30 ? 60 : 120;
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
            if (!Input.GetMouseButton(0))
                locked = false;
            if (mode != Mode.Play || bag)
                buffer = 0;
            if (!locked && Input.GetMouseButtonDown(0) && mode == Mode.Play && !bag)
                tap = .11f;
            if (mode != Mode.Play || bag)
                tap = 0;
            fire = !locked && Input.GetMouseButton(0);
            if (mode == Mode.Play && !bag && Input.GetKeyDown(KeyCode.Space))
                buffer = .12f;
        }
        else
            Drive(dt);
        Cursor.visible = bag || mode != Mode.Play;
        if (!bag && mode == Mode.Play)
        {
            carry += Mathf.Min(dt, .25f);
            while (carry >= Step && mode == Mode.Play && !(test == "bench" && stage >= 4 && tick >= 120))
            {
                carry -= Step;
                Simulate();
            }
        }
        if (mode == Mode.End)
            ending += dt;
        RenderGame(dt);
    }
    void Simulate()
    {
        tick++;
        clock += Step;
        cool -= Step;
        grace -= Step;
        shot -= Step;
        shotAge += Step;
        toastTime -= Step;
        if (test == "bench")
        {
            input = stage >= 4 ? Vector2.right : new Vector2(Mathf.Cos(clock * 1.6f), Mathf.Sin(clock * 1.6f));
            aim = input;
            fire = true;
            if (stage >= 4 && tick == 1)
                buffer = .12f;
        }
        if (test == "")
            aim = ((Vector2)cam.ScreenToWorldPoint(Input.mousePosition) - player).normalized;
        if (aim.sqrMagnitude < .1f)
            aim = Vector2.right;
        if (buffer > 0 && cool <= 0 && !rolling)
        {
            rolling = true;
            rollDir = input.sqrMagnitude > .1f ? input : aim;
            cool = cfg.rollCooldown;
            rollTime = 0;
            buffer = 0;
        }
        buffer -= Step;
        tap -= Step;
        if (rolling)
        {
            player = map.Slide(player, rollDir * cfg.rollSpeed * Mathf.Min(Step, cfg.rollDuration - rollTime), .34f);
            rollTime += Step;
            velocity = Vector2.zero;
            if (rollTime >= cfg.rollDuration)
                rolling = false;
        }
        else
        {
            velocity = Vector2.MoveTowards(velocity, input * cfg.speed, (input == Vector2.zero ? cfg.brake : cfg.accel) * Step);
            player = map.Slide(player, velocity * Step, .34f);
            if ((fire || tap > 0) && shot <= 0)
            {
                tap = 0;
                shot = Mathf.Max(shot, -Step) + cfg.shotPeriod;
                shotAge = 0;
                shots++;
                bolts.Add(new Bolt { p = player, v = aim * cfg.shotSpeed, life = 1 });
                Burst(player + aim * 1.34f, gold, 4);
            }
        }
        if (!won)
        {
            if (stress > 0)
            {
                if (mobs.Count < stress)
                    Spawn();
            }
            else if ((spawn -= Step) <= 0 && mobs.Count < 18)
            {
                Spawn();
                spawn = Mathf.Max(.52f, 1.18f - clock * .015f);
            }
            Think();
            if (hp > 0)
                Projectiles();
            if (stress > 0)
                for (int missing = stress - mobs.Count; missing > 0; missing--)
                    Spawn();
            if (stress == 0 && kills >= Target && hp > 0)
            {
                won = true;
                ending = 8;
                foreach (var m in mobs)
                    Release(m);
                mobs.Clear();
                bolts.Clear();
            }
        }
        else if ((ending -= Step) <= 0)
        {
            mode = Mode.End;
            ending = 0;
        }
        if (hp > 0)
            Collect();
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            var f = fx[i];
            f.p += f.v * Step;
            if ((f.life -= Step) <= 0)
                fx.RemoveAt(i);
        }
    }
    static Vector2 Repel(Mob a, Mob b)
    {
        float x = a.p.x - b.p.x, y = a.p.y - b.p.y;
        float sq = x * x + y * y;
        if (sq >= .81f)
            return Vector2.zero;
        if (sq < .000001f)
            return a.index > b.index ? Vector2.up : Vector2.down;
        float dist = Mathf.Sqrt(sq);
        return new Vector2(x, y) * ((.9f - dist) * 15 / dist);
    }
    void Think()
    {
        map.Route(player);
        System.Array.Clear(heads, 0, heads.Length);
        foreach (var m in mobs)
        {
            int k = Field.Cell(m.p);
            m.next = heads[k];
            heads[k] = m;
        }
        foreach (var m in mobs)
        {
            bool ranged = m.kind == 2;
            m.cooldown -= Step;
            m.flash -= Step;
            m.age += Step;
            Vector2 to = player - m.p;
            float dist = to.magnitude;
            bool canAttack = dist < (ranged ? 7.4f : 1.22f) && map.Sight(m.p, player);
            Vector2 push = Vector2.zero;
            if (slow)
            {
                foreach (var b in mobs)
                    if (b != m)
                        push += Repel(m, b);
            }
            else
            {
                int cell = Field.Cell(m.p);
                foreach (int offset in nearby)
                    for (var b = heads[cell + offset]; b != null; b = b.next)
                        if (b != m)
                            push += Repel(m, b);
            }
            if (dist < .85f)
                push -= to.normalized * (.85f - dist) * 20;
            Vector2 drive = Vector2.zero;
            if (m.wind > 0)
            {
                if ((m.wind -= Step) <= 0)
                {
                    if (ranged && map.Sight(m.p, player))
                        bolts.Add(new Bolt { p = m.p, v = m.face * 6.4f, hostile = true, life = 2.2f });
                    if (!ranged)
                    {
                        Burst(m.p + m.face * .8f, red, 5);
                        if (dist < 1.48f && Vector2.Dot(to.normalized, m.face) > .35f && map.Sight(m.p, player))
                            Hurt(14);
                    }
                    m.cooldown = ranged ? 1.65f : .94f;
                }
            }
            else
            {
                if (!canAttack)
                {
                    if ((tick + m.index) % 6 == 0 || m.dir == Vector2.zero)
                        m.dir = map.Steer(m.p, player);
                    drive = m.dir * (ranged ? 1.85f : 2.32f);
                }
                else if (m.cooldown <= 0)
                    m.wind = ranged ? .66f : .38f;
                else if (ranged && dist < 3)
                    drive = -to.normalized * 1.45f;
                m.face = canAttack ? to.normalized : m.dir;
            }
            m.move = Vector2.ClampMagnitude(drive + push + m.force, 5);
            m.force *= .83f;
        }
        foreach (var m in mobs)
            m.p = map.Slide(m.p, m.move * Step, .29f);
    }
    void Hurt(int n)
    {
        if (grace > 0 || hp <= 0 || rolling && rollTime >= cfg.immuneStart && rollTime <= cfg.immuneEnd)
            return;
        hp = Mathf.Max(stress > 0 ? 1 : 0, hp - n);
        grace = cfg.hitGrace;
        shake = cfg.shake;
        Burst(player, red, 10);
        if (hp == 0)
        {
            mode = Mode.End;
            ending = 0;
            rolling = false;
        }
    }
    void Projectiles()
    {
        for (int i = bolts.Count - 1; i >= 0; i--)
        {
            var b = bolts[i];
            bool stop = (b.life -= Step) <= 0;
            for (int s = 0; s < 3 && !stop; s++)
            {
                b.p += b.v * (Step / 3);
                if (!map.Clear(b.p, .08f))
                {
                    stop = true;
                    Burst(b.p, gold, 3);
                    break;
                }
                if (b.hostile)
                {
                    if ((player - b.p).sqrMagnitude < .215f)
                    {
                        Hurt(10);
                        stop = true;
                    }
                    if (hp <= 0)
                        return;
                    continue;
                }
                Mob victim = null;
                float best = .21f;
                foreach (var m in mobs)
                {
                    float d = (m.p - b.p).sqrMagnitude;
                    if (d < best)
                    {
                        victim = m;
                        best = d;
                    }
                }
                if (victim == null)
                    continue;
                stop = true;
                victim.flash = cfg.flash;
                victim.force = b.v.normalized * cfg.knockback;
                Burst(b.p, gold, 6);
                if (--victim.hp == 0)
                {
                    kills++;
                    mobs.Remove(victim);
                    Release(victim);
                    Burst(victim.p, red, 14);
                    foreach (var rule in pack.catalog.drops)
                        if (rule.ranged == (victim.kind == 2) && Random.value < rule.chance)
                            loot.Add(new Loot { p = victim.p, item = pack.catalog.Find(rule.id), qty = Random.Range(rule.low, rule.high + 1) });
                }
            }
            if (stop)
                bolts.RemoveAt(i);
        }
    }
    void Collect()
    {
        for (int i = loot.Count - 1; i >= 0; i--)
        {
            var l = loot[i];
            if ((player - l.p).sqrMagnitude > 1.15f || l.retry > clock || !map.Sight(player, l.p))
                continue;
            l.retry = clock + 1;
            toastTime = 1.4f;
            try
            {
                int left = pack.Add(l.item, l.qty);
                toast = left > 0 ? "背包已满   剩余物品留在地面" : $"+{l.qty}   {l.item.title}    已入包";
                l.qty = left;
                if (left == 0)
                    loot.RemoveAt(i);
            }
            catch (System.Exception e) { toast = "存档失败，物品已保留"; Debug.LogWarning(e.Message); }
        }
    }
}

