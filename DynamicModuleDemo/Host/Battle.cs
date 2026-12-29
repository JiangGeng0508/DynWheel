using Host.Contracts;

namespace Host;

// 关卡开始时记录补给和武器。重载会重试当前波，不能反复领取战利品。
internal sealed class Battle
{
    public const int LastWave = 3;
    public const int MaxHealth = 100;
    public const int Block = 30;
    public const int Counter = 10;
    public const int Healing = 40;

    private int _startHealth = MaxHealth;
    private int _startPotions = 2;
    public int Wave { get; private set; } = 1;
    public int Turn { get; private set; }
    public int Power { get; private set; } = 30;
    public int Heavy => Power * 2 + 14;
    public int Health { get; private set; }
    public int Potions { get; private set; }
    public int Energy { get; private set; }
    public EnemyPlan Enemy { get; private set; } = null!;
    public int EnemyHealth { get; private set; }
    public int Incoming => Enemy.Damage[(Turn - 1) % Enemy.Damage.Length];
    public int NextIncoming => Enemy.Damage[Turn % Enemy.Damage.Length];
    public bool WonWave => EnemyHealth == 0;
    public bool Finished => Health == 0 || (Wave == LastWave && WonWave);

    public void Start(EnemyPlan enemy)
    {
        Enemy = enemy;
        EnemyHealth = enemy.Hp;
        Health = _startHealth;
        Potions = _startPotions;
        Turn = 1;
        Energy = 0;
    }

    public void Advance(bool sharpen)
    {
        if (sharpen) Power += 8;
        _startHealth = Math.Min(MaxHealth, Health + (sharpen ? 10 : 40));
        _startPotions = Potions;
        Wave++;
    }

    public string Act(char key)
    {
        int hit = Incoming;
        int dealt;
        string action;
        switch (key)
        {
            case '1':
                action = "挥剑";
                dealt = Power;
                Energy = Math.Min(2, Energy + 1);
                break;
            case '2':
                action = hit == 0 ? "对手没有出招，格挡落空" : "格挡反击";
                dealt = hit == 0 ? 0 : Counter;
                if (hit > 0) Energy = Math.Min(2, Energy + 1);
                hit = Math.Max(0, hit - Block);
                break;
            case '3':
                if (Energy < 2) return "蓄力不足。挥剑或成功格挡可获得 1 点蓄力。";
                action = "重击";
                dealt = Heavy;
                Energy = 0;
                break;
            case '4':
                if (Potions == 0) return "药水已用完，请换一招。";
                if (Health == MaxHealth) return "生命已满，药水已保留。";
                Potions--;
                int recovered = Math.Min(Healing, MaxHealth - Health);
                Health += recovered;
                dealt = 0;
                action = $"喝药回复 {recovered} 点";
                break;
            default:
                return "请选择 1 到 4 的招式。";
        }

        dealt = Math.Min(dealt, EnemyHealth);
        EnemyHealth -= dealt;
        if (WonWave) return $"{action}造成 {dealt} 点伤害，击败了{Enemy.Name}！";
        hit = Math.Min(Health, hit);
        Health -= hit;
        Turn++;
        return $"{action}，造成 {dealt} 点伤害，受到 {hit} 点伤害。";
    }
}
