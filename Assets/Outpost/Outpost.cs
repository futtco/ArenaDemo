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
    bool bag, locked, won, rolling, fire;
    Vector2 player, velocity, aim = Vector2.right, rollDir, input, center;
    float tap, clock, rollTime, cool, grace, shot, buffer, spawn, shake, toastTime, ending, shotAge, carry;
    string toast = "", error = "";
    int kills, hp = 100, stress, serial, tick, shots;
    const float Step = 1f / 60;
    const int Target = 30;
    Font font;
    float fps;
    Pack pack;
    Camera cam;
    Field map = new Field();
    class Bolt
    {
        public Vector2 p, v; public bool hostile; public float life;
    }
    readonly List<Bolt> bolts = new List<Bolt>();
    void Start()
    {
        cam = Camera.main;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        SetupArt();
        Begin(0);
        try
        {
            pack = new Pack("outpost");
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
        bolts.Clear();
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
    }
    void Update()
    {
        if (error != "")
            return;
        float dt = Time.unscaledDeltaTime;
        fps = Mathf.Lerp(fps, 1 / Mathf.Max(dt, .0001f), .07f);
        {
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
        Cursor.visible = true;
        if (!bag && mode == Mode.Play)
        {
            carry += Mathf.Min(dt, .25f);
            while (carry >= Step && mode == Mode.Play)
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
        Projectiles();
        for (int i = fx.Count - 1; i >= 0; i--)
        {
            var f = fx[i];
            f.p += f.v * Step;
            if ((f.life -= Step) <= 0)
                fx.RemoveAt(i);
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
            }
            if (stop)
                bolts.RemoveAt(i);
        }
    }
}
