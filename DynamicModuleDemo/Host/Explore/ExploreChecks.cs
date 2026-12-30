using Host.Contracts;

namespace Host.Explore;

internal static class ExploreChecks
{
    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    public static int Run(string moduleDir)
    {
        using (var game = new ExploreSession(moduleDir))
        {
            PlayerState Walk(int steps, float forward = 0, float right = 0)
            {
                var state = game.Step(new());
                for (int i = 0; i < steps; i++)
                    state = game.Step(new(0.05f, forward, right, Sprint: true));
                return state;
            }
            void Verify(string id)
            {
                Check(game.World.Id == id, $"切换到 {id} 失败");
                Check(game.World.Seals.Count == 3, $"场景 {id} 共鸣碑数量不符");
                int count = 2 + game.Regions.Content.Count;
                Check(game.Assets == count && game.Subscriptions == count, "常驻玩家、场景及区域引用计数异常");
                Check(game.Regions.Warning is null, game.Regions.Warning ?? "区域加载失败");
                if (id is not ("aurora" or "city")) Check(count == 2, "跨场景遗留了区域");
            }

            Verify("shrine");
            var spawn = game.Step(new());
            var jump = game.Step(new(0.1f, Jump: true, Turn: 0.45f, Tilt: 0.1f));
            Check(jump.Airborne && jump.Y > spawn.Y && jump.Yaw > spawn.Yaw && jump.Pitch > spawn.Pitch, "跳跃或视角失效");
            Check(!Walk(50).Airborne, "未落地");
            game.Step(new(Home: true));
            var edge = Walk(120, -1);
            Check(edge.Z > 22 && edge.Z < game.World.Limit, "未限制地图边界");
            game.Step(new(Home: true));
            var saved = Walk(23, 1);
            Check(saved.Mask == 1 && saved.Total == 1, "未能收集第一枚星芒");
            Check(Walk(20, right: 1).X > 5, "横移失效");
            game.Step(new(Home: true));
            var post = Walk(12, 1);
            // 检查刚接触灯座时的距离，持续横移会沿圆形碰撞体滑到另一侧。
            var blocked = Walk(6, right: 1);
            float dx = blocked.X - 2.85f, dz = blocked.Z - 11;
            Check(blocked.X is > 1 and < 2.4f && MathF.Abs(post.Z - blocked.Z) < 1 &&
                dx * dx + dz * dz >= 0.739f * 0.739f, "灯笼碰撞失效");

            game.Step(new(Home: true));
            saved = Walk(23, 1);
            try { game.Switch("missing"); throw new InvalidOperationException("接受了未知场景"); }
            catch (ArgumentException) { Verify("shrine"); }
            game.Switch("dunes");
            Verify("dunes");
            Check(Walk(23, 1).Total == 2, "沙漠进度失效");
            game.Switch("aurora");
            Verify("aurora");
            Check(Walk(23, 1).Total == 3, "雪山进度失效");
            for (int i = 0; i < 4; i++)
            {
                foreach (string id in new[] { "shrine", "aurora", "dunes", "shrine", "dunes", "aurora" })
                {
                    game.Switch(id);
                    Verify(id);
                    var state = game.Step(new());
                    Check(state.Mask == 1 && state.Total == 3, "重复切换时进度丢失或重复计数");
                    if (id == "shrine") Check(state.X == saved.X && state.Z == saved.Z, "返回场景时位置丢失");
                }
            }
            int revision = game.Revision;
            game.Switch("aurora");
            Check(game.Revision == revision, "重复选择当前场景时发生了重载");
            Check(game.Step(new(Restart: true)).Total == 0, "未能重置进度");

            // 只发送普通移动指令，从三个出生点实走到全部星芒。
            void Reach(float x, float z)
            {
                var state = game.Step(new());
                for (int i = 0; i < (game.World.Id == "city" ? 1700 : 220); i++)
                {
                    float dx = x - state.X, dz = z - state.Z;
                    if (dx * dx + dz * dz < 0.04f) return;
                    state = game.Step(new(0.04f, -dz, dx, Sprint: true));
                }
                throw new InvalidOperationException($"{game.World.Id} 无法到达 ({x}, {z})，停在 ({state.X}, {state.Z})");
            }
            void Collect(int index)
            {
                var target = game.World.Stars[index];
                Reach(target.X, target.Z);
                Check((game.Step(new()).Mask & 1 << index) != 0, "接近星芒时未拾取");
            }
            int beachRevision = game.Revision;
            void VerifyRegions(params string[] ids)
            {
                Verify("aurora");
                Check(game.Revision == beachRevision, "跨区时重新加载了整张地图");
                Check(game.Regions.Content.Keys.ToHashSet().SetEquals(ids), "区域集合不符 " + string.Join(",", ids));
                Check(game.World.RegionalProps.Count == game.Regions.Content.Values.Sum(a => a.Length), "区域碰撞体残留");
            }
            VerifyRegions("camp", "coast");
            Reach(0, 20);
            VerifyRegions("camp");
            Reach(0, 16);
            // 营地冲浪板正前方，横移会被区域的碰撞体挡住。
            Reach(0, 13);
            var board = Walk(8, right: 1);
            Check(board.X < 3.4f && board.X > 2, "未加载营地冲浪板的碰撞体");
            game.Step(new(Home: true));
            VerifyRegions("camp", "coast");
            Reach(0, 0.5f);
            VerifyRegions("camp", "coast", "bay");
            int overlapVersion = game.Regions.Version;
            Reach(0, 2.5f);
            Reach(0, 0.5f);
            Check(game.Regions.Version == overlapVersion, "在预加载边缘反复装卸");
            for (int pass = 0; pass < 4; pass++)
            {
                Reach(0, -18);
                VerifyRegions("bay");
                Reach(0, 20);
                VerifyRegions("camp");
            }
            game.Regions.CheckRetired();
            Check(game.Step(new()).Mask == 1, "跨区往返后收集进度改变");
            Console.WriteLine("区域预加载、边界缓冲、碰撞、连续往返和回收通过");
            Collect(0);
            Reach(0, -5);
            VerifyRegions("coast", "bay");
            Collect(1);
            Reach(0, -5);
            Reach(-11, -7);
            Collect(2);
            game.Switch("dunes");
            Collect(0);
            Reach(0, 4);
            Reach(-14, 4);
            Collect(1);
            Reach(13, -4);
            Collect(2);
            Reach(8, -4);
            var wall = Walk(48, 1);
            Check(wall.Z is > -11.7f and < -11f && MathF.Abs(wall.X - 8) < 0.3f, "金字塔侧边的矩形碰撞失效");
            game.Switch("shrine");
            Collect(0);
            Reach(0, 0);
            Collect(1);
            Reach(0, 0);
            Reach(0, -14);
            Collect(2);
            Check(game.Step(new()).Total == 9, "没有集齐九枚星芒");
            Console.WriteLine("三处场景的星芒全部可达，收集 9 / 9");

            game.Switch("city");
            Verify("city");
            int cityRevision = game.Revision;
            Check(game.World.Regions.Count == 25 && game.World.Limit == 120, "城市规模不符");
            Check(game.Regions.Content.Count == 3, "城市出生点应只加载三个街区");
            var initial = game.Regions.Content.Keys.ToHashSet();
            void VerifyCity()
            {
                Verify("city");
                Check(game.Revision == cityRevision, "城市跨街区时重载了场景");
                Check(game.Regions.Content.Count is > 0 and <= 9, "城市加载范围未受限");
                var player = game.Step(new());
                foreach (var area in game.World.Regions)
                {
                    float distance = area.Distance(player.X, player.Z);
                    bool loaded = game.Regions.Content.ContainsKey(area.Id);
                    Check(loaded ? distance <= game.World.RegionRetain : distance > game.World.RegionPrefetch,
                        $"二维加载范围错误 {area.Id}");
                    if (!loaded) continue;
                    foreach (var proxy in area.Preview ?? [])
                        Check(game.Regions.Content[area.Id].Any(p => p.X == proxy.X && p.Z == proxy.Z &&
                            p.Height == proxy.Height && p.Kind is "cityTower" or "cityHouse" or "cityShop"),
                            "远景楼体与详细建筑不一致");
                }
                Check(game.World.RegionalProps.Count == game.Regions.Content.Values.Sum(p => p.Length),
                    "城市碰撞体未同步");
            }
            Collect(0);
            Reach(0, 83);
            Reach(-8, 83);
            var building = Walk(16, right: -1);
            Check(building.X is > -8.8f and < -8, "城市建筑碰撞失效");
            Reach(0, 83);
            Reach(0, 96);
            Reach(96, 96);
            VerifyCity();
            Check(!game.Regions.Content.Keys.ToHashSet().SetEquals(initial), "沿 X 轴移动未切换街区");
            Reach(96, 0);
            Collect(1);
            VerifyCity();
            for (int pass = 0; pass < 2; pass++)
            {
                Reach(96, -96);
                Reach(-96, -96);
                VerifyCity();
                Check(!game.Regions.Content.ContainsKey("city-4-2"), "南门区域未卸载");
                Collect(2);
                Reach(-96, 96);
                Reach(0, 96);
                VerifyCity();
            }
            // 在预加载阈值附近来回，不应在同一条边界反复装卸。
            Reach(0, 110);
            int versionAtEdge = game.Regions.Version;
            for (int i = 0; i < 4; i++) { Reach(1, 110); Reach(-1, 110); }
            Check(game.Regions.Version == versionAtEdge, "城市边界缺少滞回缓冲");
            Check(game.Regions.Loads > 25 && game.Regions.Unloads > 20, "城市往返未真正释放并重载");
            Check(game.Step(new()).Total == 12, "四境十二枚星芒未集齐");

            // 支线共鸣碑需要靠近后明确调查，调查进度跨场景保留并逐档解锁传承。
            foreach (string id in new[] { "shrine", "dunes", "aurora", "city" })
            {
                game.Switch(id);
                for (int i = 0; i < game.World.Seals.Count; i++)
                {
                    var seal = game.World.Seals[i];
                    game.Step(new(Home: true));
                    Reach(seal.Spot.X, seal.Spot.Z);
                    var before = game.Step(new());
                    Check((before.SealMask & 1 << i) == 0, $"{id} 共鸣碑重复完成");
                    var after = game.Step(new(Interact: true));
                    Check((after.SealMask & 1 << i) != 0, $"{id} 共鸣碑无法调查");
                }
            }
            var mastery = game.Step(new());
            Check(mastery.SealTotal == 12 && mastery.MasteryMask == 7, "共鸣碑传承未完整解锁");
            Console.WriteLine("四境十二座共鸣碑、调查交互与三档传承通过");
            game.Regions.CheckRetired();
            var citySaved = game.Step(new());
            game.Switch("shrine");
            Verify("shrine");
            Check(game.World.RegionalProps.Count == 0, "离城后遗留碰撞体");
            game.Switch("city");
            var cityReturn = game.Step(new());
            Check(cityReturn.X == citySaved.X && cityReturn.Z == citySaved.Z && cityReturn.Mask == 7 &&
                cityReturn.SealMask == 7 && cityReturn.SealTotal == 12,
                "返回城市时玩家状态丢失");
            var reset = game.Step(new(Restart: true));
            Check(reset.Total == 0 && reset.SealTotal == 0 && reset.MasteryMask == 0, "四境进度重置失败");
            Console.WriteLine("城市 25 街区、二维加载、碰撞、往返回收与四境 12 / 12 通过");
            game.Dispose();
            game.Dispose();
            Check(game.Assets == 0 && game.Subscriptions == 0, "未完全清理");
        }
        Console.WriteLine("ALL 3D CHECKS PASSED");
        return 0;
    }
}
