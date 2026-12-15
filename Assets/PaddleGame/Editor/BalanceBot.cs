using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PaddleGame.EditorTools
{
    /// <summary>What to test: every combination of deck x tree x bot skill x sweep value, `runs` times each.</summary>
    [Serializable]
    public class BalancePlan
    {
        public string label = "balance";
        /// <summary>Runs per variant. Each uses its own seed (seedStart, seedStart + 1, ...), the same seeds in every variant.</summary>
        public int runs = 20;
        public int seedStart = 1;
        /// <summary>A run that lives this long is cut off and counted as "cap".</summary>
        public float maxMinutes = 20f;
        /// <summary>0 = sloppy, 1 = near perfect. Several values test several bots.</summary>
        public float[] botSkills = { 0.5f };
        /// <summary>How the bot picks cards: "owned" (stacks what it already has) or "random".</summary>
        public string policy = "owned";
        /// <summary>Character indexes: 0 Classic, 1 Pyro, 2 Medic, 3 Gambler, 4 Swarm, 5 Plague.</summary>
        public int[] decks = { 0 };
        /// <summary>"none", "spine" (spine nodes), "lane" (spine + the deck's lane + bridges) or "all".</summary>
        public string[] trees = { "none" };
        /// <summary>Config changes for every run, as "Field=value".</summary>
        public string[] overrides = new string[0];
        /// <summary>Optional sweep: one config field tried at each value.</summary>
        public string sweepField = "";
        public float[] sweepValues = new float[0];
        /// <summary>Stop early (and still write what was done) when this much real time has passed.</summary>
        public float maxWallSeconds = 540f;
    }

    /// <summary>
    /// Plays the Paddle game with a simple bot, many times, and writes the results as files in BalanceReports/:
    /// runs.csv (one row per run), timeline.csv (one row per minute of each run), bosses.csv, and summary.md
    /// (the tables to read first). Needs Play Mode with the Paddle scene. See BalanceReports/README.md.
    /// </summary>
    public static class BalanceBot
    {
        private const float Dt = 0.033f;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private class Variant
        {
            public string Group;
            public int Deck;
            public string Tree;
            public float Skill;
            public string SweepField;
            public float SweepValue;
        }

        private class RunResult
        {
            public int Id;
            public Variant Variant;
            public int Seed;
            public float Survived;
            public string Ended;      // dead / cap / stuck
            public string Cause;
            public int Phase;
            public int BossesKilled;
            public int Bricks;
            public int Level;
            public int MaxBalls;
            public float HpEnd;
            public int Coins;
            public int BallsLost, Breaches;
            public long WallMs;
        }

        private class TimelineRow { public int Run; public int Minute; public float Hp, MaxHp; public int Level, BricksAlive, Balls; public float LowestY; public int Phase; }
        private class BossRow { public int Run; public int Index; public string Name; public string Ability; public float Spawned, Killed, Hp; public bool Dead; }

        // ---- Entry points ----

        [MenuItem("Paddle/Balance/Run default plan")]
        public static void RunDefaultFromMenu()
        {
            string path = Path.Combine(PlansFolder(), "default.json");
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(PlansFolder());
                File.WriteAllText(path, JsonUtility.ToJson(new BalancePlan { label = "default", runs = 10, decks = new[] { 0, 1, 2, 3, 4, 5 }, botSkills = new[] { 0.5f } }, true));
            }
            Debug.Log(RunPlanFile(path, true));
        }

        public static string RunPlanFile(string path, bool progress = false) => RunPlan(JsonUtility.FromJson<BalancePlan>(File.ReadAllText(path)), progress);

        public static string RunJson(string json) => RunPlan(JsonUtility.FromJson<BalancePlan>(json), false);

        private static string Root() => Path.Combine(Path.GetDirectoryName(Application.dataPath), "BalanceReports");
        private static string PlansFolder() => Path.Combine(Path.GetDirectoryName(Application.dataPath), "design", "balance-plans");

        // ---- The batch ----

        public static string RunPlan(BalancePlan plan, bool progress)
        {
            if (!EditorApplication.isPlaying) return "Enter Play Mode first (open the Paddle scene and press Play).";
            PaddleGameController game = UnityEngine.Object.FindFirstObjectByType<PaddleGameController>();
            if (game == null) return "No PaddleGameController in the scene.";
            if (game.State != RunState.Start && game.State != RunState.GameOver) return "The game must be at the menu (state Start), not " + game.State + ".";
            game.ForceMenu();

            List<Variant> variants = Expand(plan);
            string folder = Path.Combine(Root(), DateTime.Now.ToString("yyyyMMdd-HHmmss", Inv) + "-" + plan.label);
            Directory.CreateDirectory(folder);

            // Everything the batch changes is put back afterwards.
            string configSnapshot = JsonUtility.ToJson(game.Config);
            string savedTree = PlayerPrefs.GetString("paddle.tree", "");
            int savedCharacter = PaddleSave.Character;
            bool savedGating = SkillTree.Gating;
            float savedScale = Time.timeScale;
            var runs = new List<RunResult>();
            var timeline = new List<TimelineRow>();
            var bosses = new List<BossRow>();
            string error = null;
            System.Diagnostics.Stopwatch wall = System.Diagnostics.Stopwatch.StartNew();
            bool partial = false;

            try
            {
                Fx.Silent = true;
                game.Automated = true;
                SkillTree.Gating = false;
                foreach (string line in plan.overrides) Override(game.Config, line);

                int id = 0, total = variants.Count * plan.runs;
                foreach (Variant variant in variants)
                {
                    JsonUtility.FromJsonOverwrite(configSnapshot, game.Config);
                    foreach (string line in plan.overrides) Override(game.Config, line);
                    if (!string.IsNullOrEmpty(variant.SweepField)) Override(game.Config, variant.SweepField + "=" + variant.SweepValue.ToString(Inv));

                    for (int i = 0; i < plan.runs; i++)
                    {
                        if (wall.Elapsed.TotalSeconds > plan.maxWallSeconds) { partial = true; break; }
                        if (progress && EditorUtility.DisplayCancelableProgressBar("Paddle balance", variant.Group, id / (float)total)) { partial = true; break; }
                        runs.Add(PlayOne(game, plan, variant, plan.seedStart + i, ++id, timeline, bosses));
                    }
                    if (partial) break;
                }
            }
            catch (Exception e)
            {
                error = e.ToString();
            }
            finally
            {
                if (progress) EditorUtility.ClearProgressBar();
                Fx.Silent = false;
                game.Automated = false;
                JsonUtility.FromJsonOverwrite(configSnapshot, game.Config);
                PlayerPrefs.SetString("paddle.tree", savedTree);
                SkillTree.Reload();
                SkillTree.Gating = savedGating;
                PaddleSave.Character = savedCharacter;
                Time.timeScale = savedScale;
                game.ForceMenu();
            }

            WriteFiles(folder, plan, runs, timeline, bosses, partial, error, wall.Elapsed.TotalSeconds);
            File.WriteAllText(Path.Combine(Root(), "latest.txt"), folder);
            string note = error != null ? "ERROR (partial results written): " + error.Split('\n')[0] : partial ? "stopped early (time or cancel)" : "done";
            return note + ": " + runs.Count + " runs in " + wall.Elapsed.TotalSeconds.ToString("0") + " s. Read " + Path.Combine(folder, "summary.md");
        }

        private static List<Variant> Expand(BalancePlan plan)
        {
            var list = new List<Variant>();
            float[] sweep = string.IsNullOrEmpty(plan.sweepField) || plan.sweepValues.Length == 0 ? new float[] { float.NaN } : plan.sweepValues;
            foreach (int deck in plan.decks)
                foreach (string tree in plan.trees)
                    foreach (float skill in plan.botSkills)
                        foreach (float value in sweep)
                        {
                            bool swept = !float.IsNaN(value);
                            list.Add(new Variant
                            {
                                Deck = deck, Tree = tree, Skill = skill,
                                SweepField = swept ? plan.sweepField : "", SweepValue = swept ? value : 0f,
                                Group = "deck=" + Characters.All[deck].Name + " tree=" + tree + " skill=" + skill.ToString("0.##", Inv) + (swept ? " " + plan.sweepField + "=" + value.ToString("0.###", Inv) : ""),
                            });
                        }
            return list;
        }

        private static void Override(PaddleConfig config, string assignment)
        {
            int eq = assignment.IndexOf('=');
            if (eq < 0) throw new ArgumentException("Override should look like Field=value: " + assignment);
            string name = assignment.Substring(0, eq).Trim(), text = assignment.Substring(eq + 1).Trim();
            FieldInfo field = typeof(PaddleConfig).GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null) throw new ArgumentException("No config field called " + name);
            if (field.FieldType == typeof(float)) field.SetValue(config, float.Parse(text, Inv));
            else if (field.FieldType == typeof(int)) field.SetValue(config, Mathf.RoundToInt(float.Parse(text, Inv)));
            else if (field.FieldType == typeof(bool)) field.SetValue(config, text == "1" || text.ToLowerInvariant() == "true");
            else throw new ArgumentException("Cannot override " + name + " (" + field.FieldType.Name + ")");
        }

        // ---- One run ----

        private static RunResult PlayOne(PaddleGameController g, BalancePlan plan, Variant variant, int seed, int id, List<TimelineRow> timeline, List<BossRow> bosses)
        {
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            g.ForceMenu();
            g.SelectCharacter(variant.Deck);
            ApplyTree(variant.Tree, variant.Deck);
            UnityEngine.Random.InitState(seed);
            Bot bot = new Bot(g, variant.Skill, plan.policy, seed);
            g.Begin();

            RunResult result = new RunResult { Id = id, Variant = variant, Seed = seed, Ended = "dead", Cause = "" };
            float cap = plan.maxMinutes * 60f;
            int maxSteps = Mathf.CeilToInt(cap / Dt * 2.5f) + 20000;
            int steps = 0, idle = 0, nextMinute = 1, bossIndex = 0;
            Brick trackedBoss = null;
            BossRow bossRow = null;

            while (true)
            {
                if (++steps > maxSteps) { result.Ended = "stuck"; result.Cause = "step limit"; break; }
                switch (g.State)
                {
                    case RunState.Playing:
                        idle = 0;
                        bot.Act(Dt);
                        g.Step(Dt);
                        break;
                    case RunState.ChoosingBoon: bot.PickCard(); idle++; break;
                    case RunState.ChoosingPassive: bot.PickPassive(); idle++; break;
                    case RunState.Removing: bot.Remove(); idle++; break;
                    case RunState.Chest: g.OpenChest(); g.CloseChest(); idle++; break;
                    default: result.Ended = "stuck"; result.Cause = "state " + g.State; idle = int.MaxValue; break;
                }
                if (idle > 50) { result.Ended = "stuck"; result.Cause = "no progress in " + g.State; break; }

                result.MaxBalls = Mathf.Max(result.MaxBalls, g.BallCount);

                // Boss bookkeeping.
                Brick boss = g.CurrentBoss;
                if (boss != null && boss != trackedBoss)
                {
                    trackedBoss = boss;
                    bossRow = new BossRow { Run = id, Index = ++bossIndex, Name = Bosses.Name(bossIndex - 1), Ability = g.CurrentBossAbility.ToString(), Spawned = g.Elapsed, Hp = boss.Hp };
                    bosses.Add(bossRow);
                }
                if (bossRow != null && !bossRow.Dead && trackedBoss != null && trackedBoss.IsDead) { bossRow.Dead = true; bossRow.Killed = g.Elapsed; }

                while (g.Elapsed >= nextMinute * 60f && g.State == RunState.Playing)
                {
                    timeline.Add(Sample(g, id, nextMinute));
                    nextMinute++;
                }

                if (g.State == RunState.GameOver) { result.Ended = "dead"; result.Cause = g.GameOverReason; break; }
                if (g.Elapsed >= cap) { result.Ended = "cap"; break; }
            }

            result.Survived = g.Elapsed;
            result.Phase = g.Phase;
            result.BossesKilled = g.BossesDestroyed;
            result.Bricks = g.BricksDestroyed;
            result.Level = g.Loadout.Level;
            result.HpEnd = g.Hp;
            result.Coins = g.Coins;
            result.BallsLost = g.BallsLost;
            result.Breaches = g.BrickBreaches;
            result.WallMs = clock.ElapsedMilliseconds;
            // Leave the game ready for the next run.
            g.ForceMenu();
            return result;
        }

        private static TimelineRow Sample(PaddleGameController g, int id, int minute)
        {
            float lowest = 99f; int alive = 0;
            foreach (Brick brick in g.Bricks)
            {
                if (brick.IsDead) continue;
                alive++;
                lowest = Mathf.Min(lowest, brick.transform.position.y - brick.Size.y * 0.5f);
            }
            return new TimelineRow { Run = id, Minute = minute, Hp = g.Hp, MaxHp = g.MaxHp, Level = g.Loadout.Level, BricksAlive = alive, Balls = g.BallCount, LowestY = alive > 0 ? lowest : 99f, Phase = g.Phase };
        }

        private static void ApplyTree(string preset, int deck)
        {
            SkillTree.Reset();
            if (preset == "none") return;
            var lanes = new HashSet<Lane> { Lane.Spine };
            if (preset == "lane") { lanes.Add(Lane.Bridge); lanes.Add(DeckLane(deck)); }
            else if (preset == "all") foreach (Lane lane in Enum.GetValues(typeof(Lane))) lanes.Add(lane);
            else if (preset != "spine") throw new ArgumentException("Unknown tree preset " + preset);

            bool bought;
            do
            {
                bought = false;
                foreach (TreeNode node in SkillTree.Nodes)
                    if (node.Kind != NodeKind.Origin && lanes.Contains(node.Lane) && SkillTree.Buy(node.Id)) bought = true;
            } while (bought);
        }

        private static Lane DeckLane(int deck)
        {
            switch (deck) { case 1: return Lane.Pyro; case 2: return Lane.Medic; case 3: return Lane.Gambler; case 4: return Lane.Swarm; case 5: return Lane.Plague; default: return Lane.Spine; }
        }

        // ---- The bot ----

        private class Bot
        {
            private readonly PaddleGameController _g;
            private readonly System.Random _rng;
            private readonly float _speed, _noise, _refresh;
            private readonly bool _owned;
            private float _target, _timer;
            private readonly Dictionary<BallState, float> _aim = new Dictionary<BallState, float>();
            private readonly Dictionary<BallState, bool> _wasDown = new Dictionary<BallState, bool>();

            public Bot(PaddleGameController g, float skill, string policy, int seed)
            {
                _g = g;
                _rng = new System.Random(seed * 7919 + 13);
                skill = Mathf.Clamp01(skill);
                _speed = Mathf.Lerp(8f, 28f, skill);       // paddle units per second
                _noise = Mathf.Lerp(0.6f, 0.05f, skill);   // aiming error, units
                _refresh = Mathf.Lerp(0.25f, 0.03f, skill); // seconds between re-aims
                _owned = policy != "random";
            }

            private float Gauss() { double u = 1.0 - _rng.NextDouble(), v = _rng.NextDouble(); return (float)(Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v)); }

            public void Act(float dt)
            {
                if (_g.SkillReady) _g.UseReadySkill();

                _timer -= dt;
                if (_timer <= 0f)
                {
                    _timer = _refresh;
                    _target = Choose() + Gauss() * _noise;
                }
                float x = _g.PaddleX;
                _g.MovePaddle(Mathf.MoveTowards(x, _target, _speed * dt));
            }

            // Where the paddle should be: under the ball that lands first; with nothing coming, at the nearest drop.
            private float Choose()
            {
                PaddleConfig c = _g.Config;
                float catchY = c.PaddleY + c.PaddleHeight * 0.5f + c.BallRadius;
                float best = float.MaxValue, bestX = _g.PaddleX;
                bool anyReal = false;
                foreach (BallState ball in _g.Balls)
                {
                    bool down = ball.Direction.y < 0f;
                    if (_wasDown.TryGetValue(ball, out bool before) && !before && down) _aim[ball] = (float)(_rng.NextDouble() * 2.0 - 1.0) * 0.6f * (c.PaddleWidth * 0.5f);
                    _wasDown[ball] = down;
                    if (!down) continue;

                    float speed = c.BallSpeed * Mathf.Max(0.5f, ball.Speed);
                    float time = (ball.Position.y - catchY) / (speed * -ball.Direction.y);
                    if (time < 0f) time = 0f;
                    // Copies matter less than real balls: they cost nothing when lost.
                    float priority = time + (ball.IsCopy ? 5f : 0f);
                    if (priority >= best) continue;
                    best = priority;
                    anyReal = !ball.IsCopy;
                    _aim.TryGetValue(ball, out float aim);
                    bestX = Fold(ball.Position.x + ball.Direction.x * speed * time, c.HalfWidth - c.BallRadius) - aim;
                }
                if (best < float.MaxValue && (anyReal || best < 5.5f)) return bestX;

                // Nothing to catch soon: go for the closest drop.
                float near = float.MaxValue;
                foreach (DropState drop in _g.Drops)
                {
                    float d = Mathf.Abs(drop.View.position.x - _g.PaddleX);
                    if (d < near && drop.View.position.y < c.PaddleY + 6f) { near = d; bestX = drop.View.position.x; }
                }
                return near < float.MaxValue ? bestX : _g.PaddleX;
            }

            // A straight path that bounces off both side walls, folded back into the field.
            private static float Fold(float x, float wall)
            {
                float period = wall * 4f;
                float p = (x + wall) % period;
                if (p < 0f) p += period;
                if (p > wall * 2f) p = period - p;
                return p - wall;
            }

            public void PickCard()
            {
                IReadOnlyList<Boon> offers = _g.Offers;
                int pick = UnityEngine.Random.Range(0, offers.Count);
                if (_owned)
                {
                    for (int i = 0; i < offers.Count; i++)
                    {
                        bool has = offers[i].IsSkill ? _g.Loadout.Has((SkillType)offers[i].Type) : _g.Loadout.Has((BallType)offers[i].Type);
                        if (has) { pick = i; break; }
                    }
                }
                _g.PickBoon(pick);
            }

            public void PickPassive()
            {
                IReadOnlyList<PassiveType> offers = _g.PassiveOffers;
                int pick = UnityEngine.Random.Range(0, offers.Count);
                if (_owned)
                {
                    for (int i = 0; i < offers.Count; i++) if (_g.Loadout.PassiveLevel(offers[i]) > 0) { pick = i; break; }
                }
                _g.PickPassive(pick);
            }

            // The deck is full: drop a plain Normal ball if there is one (or the first card).
            public void Remove()
            {
                int index = 0;
                if (!_g.RemovingSkill)
                {
                    IReadOnlyList<BallType> balls = _g.Loadout.Balls;
                    for (int i = 0; i < balls.Count; i++) if (balls[i] == BallType.Normal) { index = i; break; }
                }
                _g.RemoveCopy(index);
            }
        }

        // ---- Files ----

        private static string Num(float v) => v.ToString("0.###", Inv);
        private static string Csv(string s) => s.Contains(",") || s.Contains("\"") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        private static void WriteFiles(string folder, BalancePlan plan, List<RunResult> runs, List<TimelineRow> timeline, List<BossRow> bosses, bool partial, string error, double seconds)
        {
            Directory.CreateDirectory(Root());
            string readme = Path.Combine(Root(), "README.md");
            File.WriteAllText(readme, ReadmeText());

            File.WriteAllText(Path.Combine(folder, "plan.json"), JsonUtility.ToJson(plan, true));

            var sb = new StringBuilder("run,group,deck,tree,bot_skill,sweep_field,sweep_value,seed,survived_s,ended,cause,phase,bosses_killed,bricks_destroyed,level,max_balls,hp_end,coins_unspent,balls_lost,brick_breaches,wall_ms\n");
            foreach (RunResult r in runs)
                sb.AppendLine(string.Join(",", r.Id, Csv(r.Variant.Group), Characters.All[r.Variant.Deck].Name, r.Variant.Tree, Num(r.Variant.Skill), r.Variant.SweepField, Num(r.Variant.SweepValue), r.Seed, Num(r.Survived), r.Ended, Csv(r.Cause), r.Phase, r.BossesKilled, r.Bricks, r.Level, r.MaxBalls, Num(r.HpEnd), r.Coins, r.BallsLost, r.Breaches, r.WallMs));
            File.WriteAllText(Path.Combine(folder, "runs.csv"), sb.ToString());

            sb = new StringBuilder("run,minute,hp,max_hp,level,bricks_alive,balls,lowest_brick_y,phase\n");
            foreach (TimelineRow t in timeline) sb.AppendLine(string.Join(",", t.Run, t.Minute, Num(t.Hp), Num(t.MaxHp), t.Level, t.BricksAlive, t.Balls, Num(t.LowestY), t.Phase));
            File.WriteAllText(Path.Combine(folder, "timeline.csv"), sb.ToString());

            sb = new StringBuilder("run,boss_index,name,ability,spawned_s,killed_s,time_to_kill_s,hp_at_spawn,dead\n");
            foreach (BossRow b in bosses) sb.AppendLine(string.Join(",", b.Run, b.Index, b.Name, b.Ability, Num(b.Spawned), b.Dead ? Num(b.Killed) : "", b.Dead ? Num(b.Killed - b.Spawned) : "", Num(b.Hp), b.Dead));
            File.WriteAllText(Path.Combine(folder, "bosses.csv"), sb.ToString());

            File.WriteAllText(Path.Combine(folder, "summary.md"), Summary(plan, runs, timeline, bosses, partial, error, seconds));
        }

        private static float Percentile(List<float> sorted, float p)
        {
            if (sorted.Count == 0) return 0f;
            float index = (sorted.Count - 1) * p;
            int lo = Mathf.FloorToInt(index), hi = Mathf.CeilToInt(index);
            return Mathf.Lerp(sorted[lo], sorted[hi], index - lo);
        }

        private static string Summary(BalancePlan plan, List<RunResult> runs, List<TimelineRow> timeline, List<BossRow> bosses, bool partial, string error, double seconds)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Balance report: " + plan.label);
            sb.AppendLine();
            sb.AppendLine("- Runs: " + runs.Count + (partial ? " (STOPPED EARLY, the plan asked for more)" : "") + ", took " + seconds.ToString("0") + " s.");
            sb.AppendLine("- Bot: skill " + string.Join("/", plan.botSkills.Select(s => s.ToString("0.##", Inv))) + ", card policy `" + plan.policy + "`. Runs are cut off at " + plan.maxMinutes + " min (`cap`).");
            if (plan.overrides.Length > 0) sb.AppendLine("- Config overrides: " + string.Join(", ", plan.overrides));
            if (error != null) sb.AppendLine("- **ERROR**: " + error.Split('\n')[0]);
            sb.AppendLine("- Time is game time in minutes. `reach 15` = share of runs still alive at 15:00. Phase = how many big bricks had spawned.");
            sb.AppendLine();

            var groups = runs.GroupBy(r => r.Variant.Group).ToList();
            sb.AppendLine("## Survival by variant");
            sb.AppendLine();
            sb.AppendLine("| variant | n | median | mean | p10 | p90 | reach 5 | reach 10 | reach 12 | reach 15 | cap | stuck | avg level | avg bricks | max balls (avg) | balls lost (avg) | breaches (avg) |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var group in groups)
            {
                List<float> times = group.Select(r => r.Survived).OrderBy(x => x).ToList();
                int n = group.Count();
                Func<float, string> reach = minutes => (100f * group.Count(r => r.Survived >= minutes * 60f) / n).ToString("0") + "%";
                sb.AppendLine("| " + group.Key + " | " + n + " | " + M(Percentile(times, 0.5f)) + " | " + M(times.Average()) + " | " + M(Percentile(times, 0.1f)) + " | " + M(Percentile(times, 0.9f)) +
                    " | " + reach(5) + " | " + reach(10) + " | " + reach(12) + " | " + reach(15) + " | " + group.Count(r => r.Ended == "cap") + " | " + group.Count(r => r.Ended == "stuck") +
                    " | " + group.Average(r => r.Level).ToString("0.0", Inv) + " | " + group.Average(r => r.Bricks).ToString("0", Inv) + " | " + group.Average(r => r.MaxBalls).ToString("0.0", Inv) + " | " + group.Average(r => r.BallsLost).ToString("0.0", Inv) + " | " + group.Average(r => r.Breaches).ToString("0.0", Inv) + " |");
            }

            sb.AppendLine();
            sb.AppendLine("## How runs ended");
            sb.AppendLine();
            sb.AppendLine("Share of the variant's runs that died during each phase (phase N = N-1 big bricks killed), and the cause.");
            sb.AppendLine();
            sb.AppendLine("| variant | deaths by phase | causes |");
            sb.AppendLine("|---|---|---|");
            foreach (var group in groups)
            {
                int n = group.Count();
                string phases = string.Join(" ", group.Where(r => r.Ended == "dead").GroupBy(r => r.Phase).OrderBy(p => p.Key).Select(p => "P" + p.Key + ":" + (100f * p.Count() / n).ToString("0", Inv) + "%"));
                string causes = string.Join(", ", group.GroupBy(r => r.Ended == "dead" ? r.Cause : r.Ended).Select(c => c.Key + " " + c.Count()));
                sb.AppendLine("| " + group.Key + " | " + (phases.Length > 0 ? phases : "-") + " | " + causes + " |");
            }

            sb.AppendLine();
            sb.AppendLine("## Big bricks");
            sb.AppendLine();
            sb.AppendLine("| variant | boss # | ability | seen | killed | avg time to kill (s) | avg HP |");
            sb.AppendLine("|---|---|---|---|---|---|---|");
            var byRun = runs.ToDictionary(r => r.Id);
            foreach (var group in groups)
            {
                var rows = bosses.Where(b => byRun.ContainsKey(b.Run) && byRun[b.Run].Variant.Group == group.Key).GroupBy(b => b.Index).OrderBy(g => g.Key);
                foreach (var boss in rows)
                {
                    var killed = boss.Where(b => b.Dead).ToList();
                    sb.AppendLine("| " + group.Key + " | " + boss.Key + " | " + string.Join("/", boss.Select(b => b.Ability).Distinct()) + " | " + boss.Count() + " | " + killed.Count + " | " +
                        (killed.Count > 0 ? killed.Average(b => b.Killed - b.Spawned).ToString("0.0", Inv) : "-") + " | " + boss.Average(b => b.Hp).ToString("0", Inv) + " |");
                }
            }

            sb.AppendLine();
            sb.AppendLine("## Pressure over time (average of runs still alive at that minute)");
            sb.AppendLine();
            sb.AppendLine("`lowest y` is the lowest brick's bottom edge (paddle is at -5, the line where bricks hurt is about -4.7): the lower, the closer to losing. `bricks` is bricks on the field.");
            sb.AppendLine();
            sb.AppendLine("| variant | min | alive | hp | level | bricks | balls | lowest y |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var group in groups)
            {
                var ids = new HashSet<int>(group.Select(r => r.Id));
                foreach (var minute in timeline.Where(t => ids.Contains(t.Run)).GroupBy(t => t.Minute).OrderBy(m => m.Key))
                {
                    if (minute.Key % 2 == 1 && minute.Key != 1) continue;
                    sb.AppendLine("| " + group.Key + " | " + minute.Key + " | " + minute.Count() + " | " + minute.Average(t => t.Hp).ToString("0", Inv) + " | " + minute.Average(t => t.Level).ToString("0.0", Inv) +
                        " | " + minute.Average(t => t.BricksAlive).ToString("0", Inv) + " | " + minute.Average(t => t.Balls).ToString("0.0", Inv) + " | " + minute.Average(t => t.LowestY).ToString("0.0", Inv) + " |");
                }
            }
            return sb.ToString();
        }

        private static string M(float seconds) => (seconds / 60f).ToString("0.0", Inv);

        private static string ReadmeText()
        {
            return "# BalanceReports\n\n" +
                "Written by the Paddle balance bot (Editor menu Paddle > Balance, or `BalanceBot.RunPlanFile(path)` from a script).\n" +
                "Each run of the bot makes a folder `<time>-<label>/` and writes the path of the newest one to `latest.txt`.\n\n" +
                "Read `summary.md` first. The other files are the raw data behind it:\n\n" +
                "- `runs.csv`: one row per run. `survived_s` is game seconds (a special stage freezes the clock), `ended` is dead / cap (hit the time limit) / stuck (bot problem, ignore and report), `cause` is why it died, `phase` counts big bricks spawned so far, `coins_unspent` shows coins the bot never used.\n" +
                "- `timeline.csv`: one row per minute of each run: hp, level, bricks on the field, balls, `lowest_brick_y` (the paddle is at -5, bricks hurt near -4.7).\n" +
                "- `bosses.csv`: each big brick: ability, when it appeared, how long it took to kill.\n" +
                "- `plan.json`: exactly what was tested (decks, trees, bot skill, overrides, sweep). Re-run it to reproduce.\n\n" +
                "Ready-made plans are in `design/balance-plans/` (bot-skill-check, decks, trees, sweep-brick-hp). Copy one and edit it.\n\n" +
                "Plan fields (`BalancePlan`): label, runs, seedStart, maxMinutes, botSkills, policy (owned / random), decks (0 Classic, 1 Pyro, 2 Medic, 3 Gambler, 4 Swarm, 5 Plague), trees (none / spine / lane / all), overrides (\"Field=value\" on PaddleConfig), sweepField + sweepValues.\n\n" +
                "Notes for reading results: the bot is not a human. Compare variants with each other (same seeds, same bot) rather than trusting absolute times. Bot skill 0.5 is a rough guess at an average player; calibrate by comparing with your own best runs.\n";
        }
    }
}
