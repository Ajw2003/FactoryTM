using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Managers;

/// <summary>Batch: -executeMethod TouchBuildGestureSelfCheck.Run. Prints "TBG PASS/FAIL name" per case; exits 1 on any FAIL.</summary>
public static class TouchBuildGestureSelfCheck
{
    static int fails;
    static void Check(string name, bool ok) { if (!ok) fails++; Debug.Log($"TBG {(ok ? "PASS" : "FAIL")} {name}"); }

    static string Fmt(List<Vector2Int> l) { var s = ""; foreach (var c in l) s += c; return s; }

    class Rig
    {
        public TouchBuildGesture g = new TouchBuildGesture();
        public List<string> log = new List<string>();
        public int stock = 99;
        public Rig()
        {
            g.Stock = () => stock;
            g.Lock = c => log.Add("L" + c); g.Place = c => log.Add("P" + c);
            g.PlaceLine = l => log.Add("N" + Fmt(l));
        }
        public void Tap(int x, int y, bool ui = false) { var c = new Vector2Int(x, y); g.Press(c, ui); g.Release(c); }
        public void Line(int x, int y, int tx, int ty)
        {
            g.Press(new Vector2Int(x, y), false); g.Drag(new Vector2Int(tx, ty)); g.Release(new Vector2Int(tx, ty));
        }
        public string Out => string.Join(",", log);
    }

    public static void Run()
    {
        fails = 0;
        var r = new Rig(); r.Tap(2, 2);
        Check("one-tap-locks-and-places", r.Out == "L(2, 2),P(2, 2)" && r.g.Locked == new Vector2Int(2, 2));
        r.Tap(2, 2);
        Check("same-tile-places-again", r.Out == "L(2, 2),P(2, 2),P(2, 2)");
        r.Tap(5, 5);
        Check("other-tile-moves-lock-and-places", r.log.Count == 5 && r.log[3] == "L(5, 5)" && r.log[4] == "P(5, 5)" && r.g.Locked == new Vector2Int(5, 5));

        void Dir(string name, int tx, int ty, string expect)
        {
            var q = new Rig(); q.Tap(0, 0); q.log.Clear(); q.Line(0, 0, tx, ty);
            Check(name, q.Out == "N" + expect);
        }
        Dir("line-right (longer axis x, y jitter ignored)", 3, 1, "(0, 0)(1, 0)(2, 0)(3, 0)");
        Dir("line-left", -2, 1, "(0, 0)(-1, 0)(-2, 0)");
        Dir("line-up (longer axis y)", 1, 3, "(0, 0)(0, 1)(0, 2)(0, 3)");
        Dir("line-down", -1, -2, "(0, 0)(0, -1)(0, -2)");

        var c = new Rig(); c.Tap(0, 0); c.log.Clear(); c.stock = 3; c.Line(0, 0, 8, 0);
        Check("line-capped-by-stock", c.Out == "N(0, 0)(1, 0)(2, 0)");

        var u = new Rig(); u.Tap(1, 1, true);
        Check("ui-tap-ignored", u.log.Count == 0 && !u.g.Locked.HasValue);
        var u2 = new Rig(); u2.Tap(1, 1); u2.log.Clear(); u2.g.Press(new Vector2Int(1, 1), true); u2.g.Release(new Vector2Int(1, 1));
        Check("ui-tap-on-locked-tile-no-place", u2.log.Count == 0);

        var d = new Rig(); d.Tap(0, 0); d.log.Clear(); d.g.Press(new Vector2Int(4, 4), false); d.g.Drag(new Vector2Int(7, 4)); d.g.Release(new Vector2Int(7, 4));
        Check("drag-from-unlocked-tile-no-line", d.log.Count == 0);

        Debug.Log("TBG summary fails=" + fails);
        EditorApplication.Exit(fails == 0 ? 0 : 1);
    }
}
