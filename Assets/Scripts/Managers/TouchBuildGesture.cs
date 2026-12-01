namespace Managers
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Touch build gestures (issue #7). Pure logic: grid-cell press/drag/release in, Lock/Place/PlaceLine out.
    /// Tap a tile to lock a ghost; tap it again to place one; tap elsewhere to move the lock; press on the locked
    /// tile and drag to preview a straight line (longer axis), release to place it, capped at stock.</summary>
    public class TouchBuildGesture
    {
        public Action<Vector2Int> Lock, Place;
        public Action<List<Vector2Int>> PlaceLine;
        /// <summary>Items left to place; the line is capped to this.</summary>
        public Func<int> Stock = () => int.MaxValue;

        public Vector2Int? Locked { get; private set; }
        /// <summary>Cells of the line being dragged (empty when not dragging).</summary>
        public List<Vector2Int> Preview { get; } = new List<Vector2Int>();

        bool active, ignored, onLock, dragging;
        Vector2Int pressCell;

        public void Clear() { Locked = null; Cancel(); }
        public void Cancel() { active = ignored = onLock = dragging = false; Preview.Clear(); }

        /// <summary>overUi: the caller's EventSystem.IsPointerOverGameObject(touchId); a touch that starts over UI is ignored whole.</summary>
        public void Press(Vector2Int cell, bool overUi)
        {
            Cancel();
            active = true; ignored = overUi; pressCell = cell;
            onLock = Locked.HasValue && Locked.Value == cell;
        }

        public void Drag(Vector2Int cell)
        {
            if (!active || ignored || !onLock) return;
            dragging = true;
            BuildLine(Locked.Value, cell, Preview, Stock());
        }

        public void Release(Vector2Int cell, bool overUi = false)
        {
            bool ok = active && !ignored && !overUi;
            bool wasDragging = dragging, wasOnLock = onLock;
            var line = new List<Vector2Int>(Preview);
            Cancel();
            if (!ok) return;
            if (wasDragging) { if (line.Count > 0) PlaceLine?.Invoke(line); return; }
            if (cell != pressCell) return; // a swipe off the tile is not a tap
            if (wasOnLock) Place?.Invoke(cell);
            else { Locked = cell; Lock?.Invoke(cell); Place?.Invoke(cell); } // one tap places; the lock stays so a drag from it still draws a line
        }

        /// <summary>Straight line from origin to target along the longer axis (ties go horizontal), origin included, at most max cells.</summary>
        public static void BuildLine(Vector2Int origin, Vector2Int target, List<Vector2Int> into, int max)
        {
            into.Clear();
            var d = target - origin;
            bool horiz = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            int len = Mathf.Min(Mathf.Abs(horiz ? d.x : d.y) + 1, max);
            var step = horiz ? new Vector2Int(d.x < 0 ? -1 : 1, 0) : new Vector2Int(0, d.y < 0 ? -1 : 1);
            for (int i = 0; i < len; i++) into.Add(origin + step * i);
        }
    }
}
