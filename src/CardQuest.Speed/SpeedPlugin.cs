using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

[assembly: InternalsVisibleTo("CardQuest.Speed.RuntimeCheck")]

namespace CardQuest.Speed
{
    // Time.timeScaleでゲーム全体を速くする。Card Questの待ち時間、Animator、パーティクルはすべてこの時間に従う。
    // ゲーム本体がtimeScaleに書くのは一時停止（0）と再開（1）だけで、読むのも「1のときだけクリックでスキップ」の判定だけ。
    // その呼び出し箇所を書き換え、エンジンは設定した倍率で動かしつつ、ゲームには0と1が見え続けるようにする。
    // また、ゲームはカードのクリックとドラッグをボタンを押していた時間で見分けるので、その時間も等速で測る。
    [BepInPlugin(PluginId, "Card Quest Speed", PluginVersion.Value)]
    public sealed class SpeedPlugin : BaseUnityPlugin
    {
        public const string PluginId = "aiue.cardquest.speed";
        private const string DefaultSteps = "1,2,3";
        private const float NoticeSeconds = 2f;
        private const string DisabledNotice = "Speed MOD disabled (see LogOutput.log)";

        private static readonly MethodInfo TimeScaleSetter = AccessTools.PropertySetter(typeof(Time), nameof(Time.timeScale));
        private static readonly MethodInfo TimeScaleGetter = AccessTools.PropertyGetter(typeof(Time), nameof(Time.timeScale));
        private static readonly MethodInfo DeltaTimeGetter = AccessTools.PropertyGetter(typeof(Time), nameof(Time.deltaTime));
        private static float _speed = 1f;
        private static int _rewrites;

        private ConfigEntry<float> _speedSetting;
        private ConfigEntry<KeyCode> _cycleKey;
        private float[] _steps;
        private float _noticeUntil = -1f;
        private string _noticeText;
        private GUIStyle _noticeStyle;

        internal static float Speed => _speed;
        internal IReadOnlyList<float> Steps => _steps;
        internal bool Active { get; private set; }

        private void Awake()
        {
            _speedSetting = Config.Bind("General", "Speed", 2f, new ConfigDescription(
                "ゲーム全体の速度の倍率です。CycleKeyで切り替えると保存されます。",
                new AcceptableValueRange<float>(SpeedSteps.MinimumSpeed, SpeedSteps.MaximumSpeed)));
            var steps = Config.Bind("General", "SpeedSteps", DefaultSteps,
                "CycleKeyで順に切り替える倍率です。カンマ区切りで、1から8まで指定できます。書いた順によらず小さい順に切り替わり、重複は1つにまとめます。" +
                "範囲外や読めない値は無視し、起動時にログへ警告を出します。");
            _cycleKey = Config.Bind("Keyboard", "CycleKey", KeyCode.F6, "速度の倍率を切り替えます。");
            _steps = SpeedSteps.Parse(steps.Value);
            // 書き間違えた値を黙って捨てると、F6で思った倍率にならない理由がログを見ても分からない。
            var invalid = SpeedSteps.Invalid(steps.Value);
            if (invalid.Length > 0)
                Logger.LogWarning("SpeedSteps ignores " + string.Join(", ", invalid) + ": each step must be a number from " +
                    Format(SpeedSteps.MinimumSpeed) + " to " + Format(SpeedSteps.MaximumSpeed) + ".");
            if (_steps.Length == 0)
            {
                Logger.LogWarning("SpeedSteps has no valid step; using " + DefaultSteps + ".");
                _steps = SpeedSteps.Parse(DefaultSteps);
            }
            InstallPatches(new Harmony(PluginId));
            if (!Active) return;
            SetSpeed(_speedSetting.Value, notify: false);
            Logger.LogInfo("Card Quest Speed loaded: x" + Format(_speed) + ". " + _cycleKey.Value + " cycles " +
                string.Join(", ", _steps.Select(Format)) + ".");
        }

        // 書き換える箇所はAssembly-CSharp（Steamのビルド20329684）で調べたもの。ゲームの更新で見つからなくなったら、
        // 間違った倍率で再開したりクリックでスキップできなくなったりするより、等速のまま動かす。
        private void InstallPatches(Harmony harmony)
        {
            try
            {
                var game = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == "Assembly-CSharp")
                    ?? throw new InvalidOperationException("Assembly-CSharp (the game code) is not loaded.");
                var quit = game.GetType("QuitOnBack", true);
                var player = game.GetType("GamePlayer", true);
                var story = game.GetType("StoryScreen", true);
                Patch(harmony, nameof(RewriteTimeScaleWrites),
                    Method(quit, "Update"), Method(quit, "CloseEscMenu"), Method(quit, "GoBackToMenu"));
                Patch(harmony, nameof(RewriteTimeScaleReads),
                    Coroutine(player, "CheckForSkip"), Method(story, "Update"));
                // 手札のカード、敵ターン中の防御カード、敵の特殊行動中のカードを選ぶ処理。
                Patch(harmony, nameof(RewriteClickTimers),
                    Coroutine(player, "PickCard"), Coroutine(player, "EnemyTurn"), Coroutine(player, "ActivateEnemySpecial"));
                Active = true;
            }
            catch (Exception exception)
            {
                // 1か所でも書き換えが欠けると、等速以外ではクリックでのスキップやカードのクリックが効かなくなる恐れがある。
                harmony.UnpatchSelf();
                Logger.LogError("Card Quest Speed is disabled; the game runs at normal speed: " + exception.Message);
            }
        }

        // どのメソッドも書き換える呼び出しはちょうど1か所。合計だけを見ると、ゲームの更新で1・1・1が2・1・0に変わったとき、
        // 0か所になったメソッドを見逃すので、メソッドごとに確かめる。
        // Harmonyは同じメソッドに別のパッチが追加されるたびにトランスパイラーを実行し直すので、数えるのはパッチした直後に限る。
        private static void Patch(Harmony harmony, string transpiler, params MethodBase[] methods)
        {
            foreach (var method in methods)
            {
                _rewrites = 0;
                harmony.Patch(method, transpiler: new HarmonyMethod(typeof(SpeedPlugin), transpiler));
                if (_rewrites != 1)
                    throw new InvalidOperationException(transpiler + " rewrote " + _rewrites + " call sites in " +
                        method.DeclaringType?.FullName + "." + method.Name + "; expected 1.");
            }
        }

        private static MethodInfo Method(Type type, string name) =>
            AccessTools.Method(type, name) ?? throw new MissingMethodException(type.Name, name);

        // コルーチンの中身は、コンパイラーが生成する列挙子のMoveNextに入っている。
        // ゲームの更新でコルーチンでなくなると、EnumeratorMoveNextはnullを返すか、「The given key was not present in the dictionary.」の
        // ようなどのメソッドか分からない例外を投げる（コルーチンでないQuitOnBack.Updateを渡して確かめた）。どちらもメソッド名を入れて止める。
        private static MethodInfo Coroutine(Type type, string name)
        {
            var method = Method(type, name);
            MethodInfo moveNext;
            try { moveNext = AccessTools.EnumeratorMoveNext(method); }
            catch (Exception exception) { throw NotCoroutine(type, name, exception); }
            return moveNext ?? throw NotCoroutine(type, name, null);
        }

        private static MissingMethodException NotCoroutine(Type type, string name, Exception inner) =>
            new MissingMethodException(type.Name + "." + name + " is not a coroutine; its MoveNext was not found." +
                (inner == null ? string.Empty : " (" + inner.Message + ")"), inner);

        private void Update()
        {
            if (!Input.GetKeyDown(_cycleKey.Value)) return;
            if (Active) CycleSpeed();
            // ゲームの更新などで無効になったときも、キーが壊れたと思われないように知らせる。
            else ShowNotice(DisabledNotice);
        }

        internal void CycleSpeed()
        {
            SetSpeed(SpeedSteps.Next(_steps, _speed), notify: true);
        }

        // 渡される倍率は、BepInExが範囲内に収めた設定値か、同じ範囲に絞った切り替え候補のどちらか。
        private void SetSpeed(float speed, bool notify)
        {
            _speed = _speedSetting.Value = speed;
            // 一時停止中なら止まったままにし、再開したときに新しい倍率になる。
            if (Time.timeScale != 0f) Time.timeScale = _speed;
            if (notify) ShowNotice("Speed x" + Format(_speed));
        }

        private void ShowNotice(string text)
        {
            _noticeText = text;
            _noticeUntil = Time.unscaledTime + NoticeSeconds;
        }

        private void OnGUI()
        {
            if (Time.unscaledTime > _noticeUntil) return;
            if (_noticeStyle == null) _noticeStyle = new GUIStyle(GUI.skin.box) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            var content = new GUIContent(_noticeText);
            // 無効の知らせは倍率の表示より長いので、文字の幅に合わせて広げる。
            float width = Mathf.Max(160f, _noticeStyle.CalcSize(content).x + 16f);
            GUI.Box(new Rect(16f, 16f, width, 44f), content, _noticeStyle);
        }

        // QuitOnBackは、メニューから再開するときに1、一時停止するときに0を書く。
        private static void SetGameTimeScale(float value) => Time.timeScale = value == 1f ? _speed : value;

        // GamePlayer.CheckForSkipとStoryScreen.Updateは、これが1のとき（一時停止中でないとき）だけクリックを受け付ける。
        private static float GetGameTimeScale() => Time.timeScale == _speed ? 1f : Time.timeScale;

        // GamePlayerは、カードを押している間mouseButtonDownTimerにTime.deltaTimeを足し、離したときに0.3以内ならカードを使う。
        // ゲーム内時間のままだと、3倍では普通のクリックでもこれを超え、カードが手札に戻ってしまう。
        // timeScaleは倍率か0のどちらかで、一時停止中はdeltaTimeも0になる。
        private static float GetClickDeltaTime() => Time.deltaTime / _speed;

        private static IEnumerable<CodeInstruction> RewriteTimeScaleWrites(IEnumerable<CodeInstruction> instructions) =>
            Redirect(instructions, TimeScaleSetter, nameof(SetGameTimeScale));

        private static IEnumerable<CodeInstruction> RewriteTimeScaleReads(IEnumerable<CodeInstruction> instructions) =>
            Redirect(instructions, TimeScaleGetter, nameof(GetGameTimeScale));

        // mouseButtonDownTimerを読んだ直後のTime.deltaTimeだけを書き換える。カードの移動はゲーム内時間のまま。
        private static IEnumerable<CodeInstruction> RewriteClickTimers(IEnumerable<CodeInstruction> instructions) =>
            Redirect(instructions, DeltaTimeGetter, nameof(GetClickDeltaTime),
                previous => previous.opcode == OpCodes.Ldfld && previous.operand is FieldInfo field && field.Name == "mouseButtonDownTimer");

        // originalの呼び出しをすべてreplacementに差し替える。afterを渡した場合は、直前の命令がafterに当てはまる呼び出しだけを差し替える。
        private static List<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions, MethodInfo original, string replacement,
            Func<CodeInstruction, bool> after = null)
        {
            var target = AccessTools.Method(typeof(SpeedPlugin), replacement);
            var code = instructions.ToList();
            for (int i = 0; i < code.Count; i++)
            {
                if (!code[i].Calls(original) || (after != null && (i == 0 || !after(code[i - 1])))) continue;
                code[i].operand = target;
                _rewrites++;
            }
            return code;
        }

        private static string Format(float speed) => speed.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
