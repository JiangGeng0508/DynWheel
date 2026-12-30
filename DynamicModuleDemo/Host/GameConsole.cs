using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;

namespace Host;

internal sealed class GameConsole(string moduleDir)
{
    private readonly bool _terminal = !Console.IsInputRedirected && !Console.IsOutputRedirected;
    private readonly string _config = Path.Combine(moduleDir, "config", "goblin.json");

    private void Line(ConsoleColor color, string text)
    {
        if (_terminal) Console.ForegroundColor = color;
        Console.WriteLine(text);
        if (_terminal) Console.ResetColor();
    }

    public char ReadCommand()
    {
        if (!_terminal)
        {
            var line = Console.ReadLine();
            return line is null ? 'q' : char.ToLowerInvariant(line.Trim().FirstOrDefault());
        }
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Escape) return 'q';
            if (!char.IsControl(key.KeyChar)) return char.ToLowerInvariant(key.KeyChar);
        }
    }

    public void Draw(Battle? battle, string? banner, string message, int assets, int subscriptions)
    {
        if (_terminal) Console.Clear();
        Line(ConsoleColor.DarkCyan, "  ============================================================");
        Line(ConsoleColor.Yellow,   "   /\\  烽火隘口   |   守住三波，保住城门");
        Line(ConsoleColor.DarkCyan, "  ============================================================");
        if (battle is null)
        {
            Line(ConsoleColor.Yellow, "  战斗暂停    模块已卸载");
            Console.WriteLine($"  模块代码  {Path.Combine(AppContext.BaseDirectory, "modules")}");
            Console.WriteLine($"  配置资源  {moduleDir}");
        }
        else
        {
            if (banner is not null) Line(ConsoleColor.Cyan, $"  {banner}");
            DrawBattle(battle);
        }

        Line(ConsoleColor.Yellow, $"\n  > {message}");
        Line(ConsoleColor.DarkCyan, "  ------------------------------------------------------------");
        var state = battle is null ? "无" : banner is null ? "enemy" : "enemy + ui";
        Console.WriteLine($"  模块 {state}    活跃资产 {assets}    事件订阅 {subscriptions}");
        Console.WriteLine("  [E] 改初始血量   [U] 切换 HUD   [X] 卸载   [R] 重载本波");
        Console.WriteLine("  [N] 新一局       [Q] 退出");
    }

    private void DrawBattle(Battle b)
    {
        static string Bar(int value, int max)
        {
            int filled = (value * 20 + max - 1) / max;
            return $"[{new string('#', filled)}{new string('-', 20 - filled)}] {value}/{max}";
        }

        Console.WriteLine($"  波次 {b.Wave}/{Battle.LastWave}    回合 {b.Turn}    蓄力 {b.Energy}/2    药水 {b.Potions}");
        Line(ConsoleColor.Green, $"  守卫  {Bar(b.Health, Battle.MaxHealth)}");
        Line(ConsoleColor.Red,   $"  敌人  {Bar(b.EnemyHealth, b.Enemy.Hp)}  {b.Enemy.Name}");

        if (b.Finished)
        {
            if (b.WonWave) Line(ConsoleColor.Yellow, "\n  守城胜利！三波敌人已退，烽火熄灭。");
            else Line(ConsoleColor.Red, "\n  城门失守。试试在重击来临前格挡。");
            Console.WriteLine("  [N] 重新挑战   [R] 重试本波");
        }
        else if (b.WonWave)
        {
            Line(ConsoleColor.Yellow, "\n  营火  /  选择一项补给，迎战下一波");
            Console.WriteLine("  [1] 磨剑  攻击力永久 +8，回复 10 生命");
            Console.WriteLine("  [2] 休整  回复 40 生命");
        }
        else
        {
            string intent = b.Incoming switch
            {
                0 => "蓄势，本回合不会攻击",
                > Battle.Block => $"重击！将造成 {b.Incoming} 点伤害",
                _ => $"突袭，将造成 {b.Incoming} 点伤害"
            };
            Line(ConsoleColor.Magenta, $"\n  敌方意图  {intent}    下回合 {b.NextIncoming} 点");
            Console.WriteLine($"  [1] 挥剑  伤害 {b.Power}，蓄力 +1");
            Console.WriteLine($"  [2] 格挡  减伤 {Battle.Block}，受击时反击 {Battle.Counter} 并蓄力 +1");
            Line(b.Energy == 2 ? ConsoleColor.Yellow : ConsoleColor.Gray,
                $"  [3] 重击  伤害 {b.Heavy}，消耗 2 点蓄力");
            Console.WriteLine($"  [4] 喝药  回复 {Battle.Healing} 生命，消耗一回合");
        }
    }

    public bool EditHealth(out string message)
    {
        try
        {
            var data = JsonNode.Parse(File.ReadAllText(_config))?.AsObject()
                ?? throw new InvalidDataException("需要 JSON 对象");
            Console.WriteLine($"\n  正在编辑 {_config}");
            Console.WriteLine($"  当前 hp = {data["hp"]}。输入新值后回车会写入文件并重载。直接回车取消。");
            Console.Write("  hp [1-9999] > ");
            var input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input))
            {
                message = "已取消，配置未更改。";
                return false;
            }
            if (!int.TryParse(input, out int hp) || hp is < 1 or > 9999)
            {
                message = "请输入 1 到 9999 之间的整数。配置未更改。";
                return false;
            }
            data["hp"] = hp;
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };
            var temp = _config + $".{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllText(temp, data.ToJsonString(options) + Environment.NewLine);
                File.Move(temp, _config, overwrite: true);
            }
            finally { File.Delete(temp); }

            message = $"已保存 hp = {hp}，本波重新开始。";
            return true;
        }
        catch (Exception ex)
        {
            message = $"编辑失败，请检查 {_config}。{ex.Message}";
            return false;
        }
    }
}
