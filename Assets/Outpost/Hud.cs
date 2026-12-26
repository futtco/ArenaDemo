using UnityEngine;

public partial class Outpost
{
    Font font;
    GUIStyle label;
    static void Box(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    void Text(float x, float y, float w, float h, string s, int size, Color c, bool left = false)
    {
        label.fontSize = size;
        label.normal.textColor = c;
        label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x, y, w, h), s, label);
    }
    bool Button(int x, int y, int width, string title, bool primary = false)
    {
        var rect = new Rect(x, y, width, 50);
        bool over = rect.Contains(Event.current.mousePosition);
        Box(x, y, width, 50, over ? paper : primary ? mint : Hex("29414D"));
        Text(x, y, width, 50, title, 20, primary || over ? ink : paper);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }
    float fps;
    void OnGUI()
    {
        label ??= new GUIStyle { font = font };
        float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * s) / 2, (Screen.height - 720 * s) / 2), Quaternion.identity, Vector3.one * s);
        if (error != "")
        {
            Box(0, 300, 1280, 100, ink);
            Text(0, 300, 1280, 100, error, 21, red);
            return;
        }
        if (pack == null)
            return;
        if (mode != Mode.Home)
        {
            Box(28, 26, 298, 86, ink);
            Box(28, 26, 5, 86, mint);
            Text(48, 35, 254, 26, $"生命   {hp} / 100", 17, paper, true);
            Box(48, 65, 254, 9, Hex("384753"));
            Box(48, 65, 2.54f * hp, 9, hp <= 30 ? red : mint);
            Text(48, 77, 160, 29, cool <= 0 ? "空格    闪避就绪" : $"闪避    {cool:0.0} 秒", 15, muted, true);
            Box(190, 90, 112 * Mathf.Clamp01(1 - cool / cfg.rollCooldown), 4, gold);
            Box(990, 26, 262, 64, ink);
            Text(990, 26, 262, 64, stress == 0 ? $"击败    {kills:00}  /  {Target}" : $"存活 {mobs.Count}    击败 {kills}", 22, gold);
            Text(0, 660, 1280, 36, won ? $"区域安全    {Mathf.CeilToInt(ending)} 秒后撤离" : $"B    背包 {pack.Used} / 30         ESC    暂停         F3    帧率上限 {Application.targetFrameRate}        {fps:0} FPS", 17, paper);
            if (toastTime > 0)
            {
                Box(462, 556, 356, 42, ink);
                Text(462, 556, 356, 42, toast, 18, gold);
            }
            if (!bag && mode == Mode.Play && test == "")
            {
                var p = Event.current.mousePosition;
                Box(p.x - 11, p.y - 1, 22, 2, paper);
                Box(p.x - 1, p.y - 11, 2, 22, paper);
                Box(p.x - 2, p.y - 2, 4, 4, red);
            }
        }
        if (mode != Mode.Play || bag)
            Box(-2000, -2000, 5280, 4720, new Color(.025f, .06f, .095f, .58f));
        if (bag)
        {
            Box(140, 46, 1000, 625, ink);
            Text(178, 63, 470, 60, "物资背包", 30, paper, true);
            Text(752, 70, 200, 48, $"已用    {pack.Used} / 30", 19, mint);
            if (Button(969, 69, 138, "关闭   B"))
            {
                bag = false;
                locked = true;
            }
            for (int i = 0; i < 30; i++)
            {
                int x = 174 + i % 6 * 157, y = 142 + i / 6 * 100;
                Box(x, y, 146, 90, Hex("223541"));
                var slot = pack.slots[i];
                if (slot.qty == 0)
                {
                    Text(x + 9, y + 5, 40, 23, (i + 1).ToString("00"), 14, Hex("63808D"), true);
                    continue;
                }
                var item = pack.catalog.Find(slot.id);
                Color c = ItemColor(item);
                Box(x, y, 146, 3, c);
                Text(x + 9, y + 11, 50, 46, item.icon == "chip" ? "◆" : item.icon == "card" ? "▤" : "✚", 30, c);
                Text(x + 55, y + 11, 86, 46, item.title, 18, paper);
                Text(x, y + 55, 146, 27, $"{slot.qty} / {item.limit}", 17, c);
            }
        }
        else if (mode == Mode.Home)
        {
            Box(80, 54, 456, 612, ink);
            Box(80, 54, 456, 5, mint);
            Text(120, 89, 380, 28, "OUTPOST    /    301", 18, mint, true);
            Text(118, 117, 400, 88, "封锁区", 61, paper, true);
            Text(120, 206, 390, 36, "击败 30 名感染者，带回散落的物资。", 19, muted, true);
            if (Button(120, 268, 376, "开始行动", true))
                Begin(0);
            if (Button(120, 330, 182, "物资背包"))
                bag = true;
            if (Button(314, 330, 182, "退出游戏"))
                Application.Quit();
            Text(120, 405, 380, 32, "压力测试     /     活跃敌人数", 16, gold, true);
            for (int i = 0; i < 3; i++)
            {
                int n = i == 0 ? 100 : i == 1 ? 500 : 1000;
                if (Button(120 + i * 129, 448, 118, n.ToString()))
                    Begin(n);
            }
            Text(120, 535, 390, 90, "WASD   移动       鼠标左键   连射\n空格   翻滚           靠近物资自动拾取\nB   背包                ESC   暂停", 17, muted, true);
        }
        else if (mode == Mode.Pause || mode == Mode.End && ending > .65f)
        {
            Box(420, 145, 440, 430, ink);
            Text(420, 168, 440, 68, mode == Mode.Pause ? "行动暂停" : won ? "撤离成功" : "行动失败", 36, paper);
            Text(420, 234, 440, 40, $"击败 {kills}     /     行动时间 {clock:0.0} 秒", 18, gold);
            if (mode == Mode.Pause && Button(470, 289, 340, "继续行动", true))
            {
                mode = Mode.Play;
                locked = true;
            }
            if (Button(470, 352, 340, "重新开始", mode == Mode.End))
                Begin(stress);
            if (Button(470, 415, 340, "查看背包"))
                bag = true;
            if (Button(470, 478, 340, "返回主菜单"))
            {
                Begin(0);
                mode = Mode.Home;
            }
        }
        if (test == "record" || test == "restore")
        {
            Box(368, 5, 544, 43, ink);
            Text(368, 5, 544, 43, test == "restore" ? "重启客户端    /    从 SQLite 恢复背包" : bag ? "拾取完成    /    同类物资自动堆叠" : "行动演示    /    击败感染者并靠近掉落物", 18, gold);
        }
    }
}
