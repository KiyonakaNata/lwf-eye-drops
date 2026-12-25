// LWF Eye Drops — 偽社員証の絵
//
// 契約「偽社員証」（BuyFamsPact）の絵は、ゴブリン（マップ上のちびキャラ）と社員証の固定の1枚
// （spriteAddress = BuyFams）。実際の候補は、今回のスポンサーが提供しない使い魔4体（そこから2体が当たる）。
// ゴブリンを候補の4体に描き替える。差し替えの仕組みは PactArt.cs、ちびキャラの描き方は SpineFigure.cs。
//
// -- 本体の仕様（2026-11-10 に 0.31.1 の逆コンパイル・0.31.2 の実機で確認）-------------
// - 候補は GetNonSponsorFams: 実装済みの使い魔のうち、スポンサー（ゲヘナ含む）が提供しないもの。
//   スポンサーはベルフェゴール＋2体＋ゲヘナなので、ウィッチを除く6種から2体を引いた4体になる
//   （0.34.0 で給仕フェアリーが入るまでは5種から3体だった）
// - 元の絵のゴブリンは、マップ上の使い魔の正面の待機（f/act_idle の 0 秒）を、中身の左上原点で (2,2)〜(204,277)
//   （高さ 275px）に置いたもの
// - 社員証の左の縁は x = 244 − 0.25·y（中身の左上原点・下向き）。外側に 2〜3px の暗い縁取りがあり、その外は
//   ゴブリンまで 2px 以上透明
//
// -- 何をするか（ユーザーとラフで決めた・3体の版 2026-11-10・4体の版 2026-12-25）--------------------
// - 4体を、ひし形を崩した一塊に寄せる。どの組も同じ並びに見えないように、傾き・ずれ方・誰が手前かは組ごとに変え、
//   計算で決めた15組の表（Layouts）を持つ（art/work/cluster.py。顔が隠れないこと・手前の子と崩し方が偏らないこと）
// - 大きさはそろえる（ユーザー指定）: 元のゴブリンの縮尺 × キャラごとの係数 × 塊の倍率。係数は「頭の幅でそろえる値」と
//   「全体の高さでそろえる値」の中間（頭だけでそろえると、サラマンダーとレイヴンが道具ごと大きくなりすぎた）
// - 塊の倍率は組ごと（0.55〜0.57）
// - 社員証は一番手前（ユーザー指定）: 元の絵から縁の線の 3px 外より右を切り抜き、最後に重ねる
// - 元の絵の中身（390x306）は 443x324 の枠の右下寄り（x 53〜・y 18〜）にあり、ゲームは枠ごと表示する。中身の中に
//   収めると左が 55px ほど空いて見えたので、枠の左端から使う
// - だめだった並べ方（4体）: 2体ずつ2段（右下が社員証に隠れる）・奥3体と手前1体（手前だけ目立つ）・全組同じひし形（詰まって
//   見え、どの組も同じに見える）・重ねずに散らす（仲が悪そうに見える）
// 候補が4体でないときは元の絵のまま。

using System;
using System.Collections.Generic;
using BepInEx.Logging;
using Fams.EditIfFamAdd;
using UnityEngine;

namespace LwfEyeDrops
{
    internal static class FakeIdIcon
    {
        private const string Skin = "f";
        private const string Animation = "f/act_idle";
        private const int Count = 4;
        private const float VanillaHeight = 275f;  // 元の絵のゴブリンの高さ（px）

        // 社員証の左の縁の 3px 外: x = CardX0 + CardSlope·y（中身の左上原点・下向き）
        private const float CardX0 = 241f, CardSlope = -0.25f;

        // 見た目の大きさをそろえる係数（頭の幅・全体の高さを目で測って決めた）
        private static readonly Dictionary<FamType, float> Sizes = new Dictionary<FamType, float>
        {
            { FamType.Worker, 1.0f }, { FamType.Caretaker, 0.98f }, { FamType.Transporter, 1.2f },
            { FamType.Farmer, 0.91f }, { FamType.Smelter, 0.98f }, { FamType.Crafter, 0.97f },
        };

        // 組ごとの配置: 塊の倍率、続けて奥から描く順に { 候補の何番目か, 左端 x, 下端 y }（枠 443x324 の左上原点・下向きの px）
        private static readonly Dictionary<string, float[]> Layouts = new Dictionary<string, float[]>
        {
            { "Worker+Caretaker+Transporter+Farmer", new[] { 0.55f, 2, 72, 215, 1, 10, 228, 0, 135, 263, 3, 45, 301 } },
            { "Worker+Caretaker+Transporter+Smelter", new[] { 0.57f, 2, 85, 223, 1, 10, 218, 0, 128, 278, 3, 22, 300 } },
            { "Worker+Caretaker+Transporter+Crafter", new[] { 0.55f, 2, 89, 199, 1, 17, 195, 0, 131, 253, 3, 17, 316 } },
            { "Worker+Caretaker+Farmer+Smelter", new[] { 0.57f, 1, 52, 180, 2, 120, 222, 3, 6, 250, 0, 96, 314 } },
            { "Worker+Caretaker+Farmer+Crafter", new[] { 0.57f, 1, 64, 180, 2, 132, 222, 3, 6, 294, 0, 108, 314 } },
            { "Worker+Caretaker+Smelter+Crafter", new[] { 0.57f, 3, 66, 214, 1, 6, 233, 0, 135, 270, 2, 46, 303 } },
            { "Worker+Transporter+Farmer+Smelter", new[] { 0.57f, 1, 41, 212, 2, 120, 218, 3, 6, 247, 0, 96, 310 } },
            { "Worker+Transporter+Farmer+Crafter", new[] { 0.57f, 1, 31, 215, 2, 120, 203, 3, 6, 298, 0, 123, 308 } },
            { "Worker+Transporter+Smelter+Crafter", new[] { 0.57f, 1, 74, 212, 2, 6, 212, 3, 112, 290, 0, 65, 310 } },
            { "Worker+Farmer+Smelter+Crafter", new[] { 0.57f, 2, 60, 164, 1, 132, 219, 3, 6, 292, 0, 108, 312 } },
            { "Caretaker+Transporter+Farmer+Smelter", new[] { 0.57f, 0, 37, 185, 2, 115, 208, 1, 6, 309, 3, 103, 297 } },
            { "Caretaker+Transporter+Farmer+Crafter", new[] { 0.56f, 1, 79, 218, 0, 6, 214, 3, 95, 300, 2, 15, 301 } },
            { "Caretaker+Transporter+Smelter+Crafter", new[] { 0.57f, 1, 81, 220, 0, 6, 215, 3, 97, 303, 2, 18, 297 } },
            { "Caretaker+Farmer+Smelter+Crafter", new[] { 0.57f, 0, 42, 188, 1, 120, 211, 3, 6, 306, 2, 108, 300 } },
            { "Transporter+Farmer+Smelter+Crafter", new[] { 0.57f, 0, 31, 220, 1, 120, 208, 3, 6, 303, 2, 108, 297 } },
        };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static ManualLogSource Log { get { return EyeDropsPlugin.Log; } }

        // PactArt から呼ばれる。作れないときは null（元の絵のまま）
        internal static Sprite Make(Sprite original, IReadOnlyList<FamType> fams)
        {
            if (fams.Count != Count) return null;
            foreach (var f in fams) if (!Sizes.ContainsKey(f)) return null;
            var key = fams[0] + "+" + fams[1] + "+" + fams[2] + "+" + fams[3];
            float[] layout;
            if (!Layouts.TryGetValue(key, out layout)) { Log.LogWarning("[fakeid] no layout for " + key); return null; }
            Sprite sprite;
            if (Cache.TryGetValue(key, out sprite) && sprite != null) return sprite;
            var watch = System.Diagnostics.Stopwatch.StartNew();

            // 縮尺の基準は元の絵のゴブリン（候補に居なくても読む）
            var reference = SpineFigure.GetPose(FamType.Worker, Skin, Animation, 0);
            float unit = VanillaHeight / reference.Height;
            var poses = new SpineFigure.Pose[Count];
            for (int i = 0; i < Count; i++) poses[i] = SpineFigure.GetPose(fams[i], Skin, Animation, 0);

            sprite = PactArt.Compose(original, "BuyFams " + key, c =>
            {
                float k = PactArt.SuperSample;
                float frameTop = c.Top - original.rect.height;  // 枠の上端（中身の左上原点・下向き）
                for (int n = 1; n < layout.Length; n += 3)
                {
                    int i = (int)layout[n];
                    var at = c.ToTarget(layout[n + 1] - c.Left, frameTop + layout[n + 2]);
                    SpineFigure.Draw(poses[i], unit * Sizes[fams[i]] * layout[0] * k, at.x, at.y);
                }
                // 社員証: (x − Left) ≥ CardX0 + CardSlope·(Top − y)  →  x + CardSlope·y − Left − CardX0 − CardSlope·Top ≥ 0
                PactArt.DrawOriginal(original, new PactArt.HalfPlane(1, CardSlope, -c.Left - CardX0 - CardSlope * c.Top));
            });
            Cache[key] = sprite;
            Log.LogInfo("[fakeid] built " + key + " in " + watch.ElapsedMilliseconds + " ms");
            return sprite;
        }

#if DEV
        // 開発用: 起動後に全15組を BepInEx/cache/fake_id/ に書き出す（並びは本体の候補の並び＝FamType の順）
        internal static System.Collections.IEnumerator DumpAll()
        {
            var fams = new List<FamType> { FamType.Worker, FamType.Caretaker, FamType.Transporter, FamType.Farmer, FamType.Smelter, FamType.Crafter };
            var sets = new List<List<FamType>>();
            for (int a = 0; a < fams.Count; a++)
                for (int b = a + 1; b < fams.Count; b++)
                    for (int d = b + 1; d < fams.Count; d++)
                        for (int e = d + 1; e < fams.Count; e++)
                            sets.Add(new List<FamType> { fams[a], fams[b], fams[d], fams[e] });
            return PactArt.Dump("BuyFams", "fake_id", sets, Make, 7f);
        }

        // 開発用: 6種を1体ずつ、元のゴブリンの縮尺の2倍で書き出す（fake_id/fig_*.png）。配置を手元で詰めるため
        internal static System.Collections.IEnumerator DumpFigures()
        {
            yield return new WaitForSeconds(9f);
            try
            {
                var dir = System.IO.Path.Combine(BepInEx.Paths.CachePath, "fake_id");
                System.IO.Directory.CreateDirectory(dir);
                var reference = SpineFigure.GetPose(FamType.Worker, Skin, Animation, 0);
                float unit = VanillaHeight / reference.Height;
                Log.LogInfo("[fakeid] unit=" + unit + " px per Spine unit (goblin height " + reference.Height + ")");
                foreach (var fam in Sizes.Keys)
                {
                    try
                    {
                        var p = SpineFigure.GetPose(fam, Skin, Animation, 0);
                        float scale = unit * 2;
                        int w = Mathf.CeilToInt(p.Width * scale), h = Mathf.CeilToInt(p.Height * scale);
                        var png = PactArt.RenderToPng(w, h, () => SpineFigure.Draw(p, scale * PactArt.SuperSample, 0, 0));
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "fig_" + fam + ".png"), png);
                        Log.LogInfo("[fakeid] fig " + fam + " " + w + "x" + h + " bounds=(" + p.MinX + "," + p.MinY + ")-(" + p.MaxX + "," + p.MaxY + ")");
                    }
                    catch (Exception e) { Log.LogWarning("[fakeid] fig " + fam + ": " + e); }
                }
            }
            catch (Exception e) { Log.LogWarning("[fakeid] figs: " + e); }
        }
#endif
    }
}
