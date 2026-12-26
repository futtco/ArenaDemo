using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public partial class Outpost
{
    string test = "", folder;
    int frame, stage;
    bool skipFrame;
    float elapsed;
    readonly List<float> times = new List<float>();
    void SetupTest()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-trial");
        if (i >= 0 && i + 1 < args.Length)
            test = args[i + 1];
        pack = new Pack(test == "" ? "outpost" : test == "record" || test == "restore" ? "captureFinal" : "trial301");
        if (test == "")
            return;
        Application.runInBackground = true;
        folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Evidence");
        Directory.CreateDirectory(folder);
        Debug.Log($"{SystemInfo.processorType} {SystemInfo.systemMemorySize}MB {SystemInfo.graphicsDeviceName} {SystemInfo.operatingSystem} {Screen.width}x{Screen.height}");
        if (test == "bench")
        {
            CheckRules();
            NextTrial();
            return;
        }
        if (test == "crowd")
        {
            Begin(1000);
            StartCoroutine(Capture());
            return;
        }
        if (test == "record" || test == "restore" || test == "menu")
        {
            Time.captureFramerate = 20;
            Random.InitState(301);
            if (test == "record")
                Begin(0);
            if (test == "restore")
                bag = true;
            StartCoroutine(Capture());
        }
    }
    IEnumerator Capture()
    {
        int count = test == "record" ? 300 : test == "menu" ? 4 : test == "crowd" ? 12 : 70;
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, test + i.ToString("D4") + ".jpg"), t.EncodeToJPG(90));
            Destroy(t);
        }
        Debug.Log($"END {test} kills={kills} slots={pack.Used}");
        Application.Quit();
    }
    void CheckRules()
    {
        void Verify(bool value, string label)
        {
            if (!value)
                throw new InvalidOperationException(label);
            Debug.Log("PASS " + label);
        }
        using (var db = new Pack(null))
        {
            var chip = db.catalog.Find(101);
            Verify(db.Add(chip, 13) == 0 && db.slots[1].qty == 3, "split");
            Verify(db.Add(db.catalog.Find(103), 29) == 1 && db.Used == 30, "unique and capacity");
            Verify(db.Add(chip, 9) == 2 && db.slots[1].qty == 10, "partial pickup");
        }
        Begin(1000);
        foreach (var m in mobs)
            if (!map.Clear(m.p, .29f) || m.p.sqrMagnitude < 25)
                throw new System.Exception("spawn");
        Verify(mobs.Count == 1000, "spawn");
        Begin(0);
        mobs.Clear();
        rolling = true;
        rollTime = .1f;
        Hurt(10);
        Verify(hp == 100, "roll immunity");
        rolling = false;
        Hurt(10);
        Hurt(10);
        Verify(hp == 90, "hit grace");
        Vector2 pos = new Vector2(3, 3);
        for (int i = 0; i < 40; i++)
            pos = map.Slide(pos, Vector2.right * .23f, .34f);
        Verify(pos.x < 4.5f && !map.Sight(pos, new Vector2(7, 3)), "wall");
        player = pos;
        grace = 0;
        bolts.Add(new Bolt { p = new Vector2(7, 3), v = Vector2.left * 6, hostile = true, life = 1 });
        for (int i = 0; i < 50; i++)
            Projectiles();
        Verify(hp == 90 && bolts.Count == 0, "blocked projectile");
        Hurt(100);
        Verify(mode == Mode.End, "defeat");
        Begin(0);
        Verify(hp == 100 && kills == 0 && bolts.Count == 0, "restart");
        kills = Target;
        Simulate();
        Verify(won && mobs.Count == 0, "extraction");
        for (int i = 0; i < 485 && mode == Mode.Play; i++)
            Simulate();
        Verify(mode == Mode.End, "victory");
    }
    void NextTrial()
    {
        Random.InitState(301);
        slow = stage == 2;
        Application.targetFrameRate = stage < 4 ? -1 : 30 << (stage - 4);
        Begin(stage == 0 ? 100 : stage == 1 ? 500 : stage < 4 ? 1000 : 0);
        if (stage >= 4)
        {
            mobs.Clear();
            spawn = 100;
        }
        elapsed = 0;
        times.Clear();
        skipFrame = true;
    }
    void Drive(float dt)
    {
        frame++;
        if (test == "record")
        {
            if (frame >= 246)
            {
                bag = true;
                return;
            }
            float best = float.MaxValue;
            foreach (var m in mobs)
            {
                Vector2 delta = m.p - player;
                if (delta.sqrMagnitude < best && map.Sight(player, m.p))
                {
                    aim = delta.normalized;
                    best = delta.sqrMagnitude;
                }
            }
            fire = best < 130;
            input = Vector2.zero;
            best = 1000;
            foreach (var l in loot)
            {
                var delta = l.p - player;
                if (delta.sqrMagnitude < best && map.Sight(player, l.p, .35f))
                {
                    input = delta.normalized;
                    best = delta.sqrMagnitude;
                }
            }
        }
        if (test != "bench")
            return;
        if (skipFrame)
        {
            skipFrame = false;
            carry = -Mathf.Min(dt, .25f);
            return;
        }
        elapsed += dt;
        if (stage >= 4)
        {
            input = Vector2.right;
            aim = Vector2.right;
            fire = true;

            if (tick < 120)
                return;
            Debug.Log($"CONTROL cap={Application.targetFrameRate} ticks={tick} x={player.x:F3} shots={shots} cd={cool:F3} actual={tick / 60f / elapsed:F2}s/s");
        }
        else
        {
            input = new Vector2(Mathf.Cos(clock * 1.6f), Mathf.Sin(clock * 1.6f));
            aim = input;
            fire = true;
            if (elapsed > 2)
                times.Add(dt * 1000);
            if (elapsed < 8)
                return;
            times.Sort();
            float sum = 0;
            foreach (float t in times)
                sum += t;
            Debug.Log($"BENCH N={stress} slow={slow} live={mobs.Count} kills={kills} ticks={tick} frames={times.Count} FPS={1000 * times.Count / sum:F2} mean={sum / times.Count:F3}ms P95={times[(int)(times.Count * .95f)]:F3}ms");
        }
        if (++stage == 7)
        {
            test = "done";
            Application.Quit();
            return;
        }
        NextTrial();
        carry = -Mathf.Min(dt, .25f);
    }
}
