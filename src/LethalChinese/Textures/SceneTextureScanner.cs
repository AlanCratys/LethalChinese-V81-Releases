using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LethalChinese.Textures;

/// <summary>
/// Incremental, time-budgeted scene walker for texture and sign localization.
/// Avoids single-frame GetComponentsInChildren spikes during dungeon landing by
/// spreading traversal across frames (default 0.5 ms or 256 steps per frame).
/// </summary>
internal sealed class SceneTextureScanner : IDisposable
{
    private struct NodeCursor
    {
        public Transform Node;
        public int NextChild;
        public int ObservedChildCount;
        public Transform? PreviousChild;

        public NodeCursor(Transform node)
        {
            Node = node;
            NextChild = 0;
            ObservedChildCount = 0;
            PreviousChild = null;
        }
    }

    private sealed class TransformRefComparer : IEqualityComparer<Transform>
    {
        public static readonly TransformRefComparer Instance = new();
        public bool Equals(Transform? x, Transform? y) => ReferenceEquals(x, y);
        public int GetHashCode(Transform obj) => RuntimeHelpers.GetHashCode(obj);
    }

    private static readonly long DefaultMaxTicksPerFrame = Math.Max(1L, Stopwatch.Frequency / 2000L); // 0.5 ms
    private const int DefaultMaxStepsPerFrame = 256;

    private readonly Action<Renderer> _onRenderer;
    private readonly Action<EntranceTeleport>? _onActiveDoor;
    private readonly int _targetSceneHandle;
    private readonly bool _allLoadedScenes;
    private IEnumerator<bool>? _enumerator;

    public string ScopeLabel { get; }
    public bool IsAllLoadedScenes => _allLoadedScenes;

    public SceneTextureScanner(
        Action<Renderer> onRenderer,
        Action<EntranceTeleport>? onActiveDoor,
        Scene? specificScene = null)
    {
        _onRenderer = onRenderer;
        _onActiveDoor = onActiveDoor;
        if (specificScene.HasValue)
        {
            _targetSceneHandle = specificScene.Value.handle;
            _allLoadedScenes = false;
            ScopeLabel = specificScene.Value.name;
        }
        else
        {
            _targetSceneHandle = 0;
            _allLoadedScenes = true;
            ScopeLabel = "AllLoadedScenes";
        }
        _enumerator = Walk().GetEnumerator();
    }

    /// <summary>
    /// Advances the scan within the per-frame time and step budget.
    /// Returns true if more work remains; false when finished or cancelled.
    /// </summary>
    public bool Pump(int maxSteps = DefaultMaxStepsPerFrame, long maxTicks = 0)
    {
        if (_enumerator == null)
            return false;

        long budget = maxTicks > 0 ? maxTicks : DefaultMaxTicksPerFrame;
        long start = Stopwatch.GetTimestamp();

        for (int step = 0; step < maxSteps; step++)
        {
            if (!_enumerator.MoveNext())
            {
                Dispose();
                return false;
            }

            if (_enumerator == null)
                return false;

            if (Stopwatch.GetTimestamp() - start >= budget)
                return true;
        }

        return true;
    }

    public void Dispose()
    {
        var e = _enumerator;
        _enumerator = null;
        e?.Dispose();
    }

    private IEnumerable<bool> Walk()
    {
        var roots = new List<GameObject>();
        var renderers = new List<Renderer>();
        var stack = new Stack<NodeCursor>();
        var visited = new HashSet<Transform>(TransformRefComparer.Instance);

        try
        {
            int sceneCount = SceneManager.sceneCount;
            for (int si = 0; si < sceneCount; si++)
            {
                if (si >= SceneManager.sceneCount)
                    break;

                var scene = SceneManager.GetSceneAt(si);
                if (!scene.IsValid() || !scene.isLoaded)
                    continue;
                if (!_allLoadedScenes && scene.handle != _targetSceneHandle)
                    continue;

                roots.Clear();
                if (roots.Capacity < scene.rootCount)
                    roots.Capacity = scene.rootCount;
                scene.GetRootGameObjects(roots);
                yield return true;

                for (int ri = 0; ri < roots.Count; ri++)
                {
                    if (!scene.IsValid() || !scene.isLoaded)
                        break;

                    var root = roots[ri];
                    if (root == null)
                    {
                        yield return true;
                        continue;
                    }

                    Transform? next = root.transform;
                    while (next != null || stack.Count > 0)
                    {
                        if (!scene.IsValid() || !scene.isLoaded)
                            break;

                        if (next != null)
                        {
                            var current = next;
                            next = null;
                            if (!visited.Add(current))
                            {
                                yield return true;
                                continue;
                            }

                            stack.Push(new NodeCursor(current));

                            // Only query active EntranceTeleport components (LethalPerformance rule).
                            if (_onActiveDoor != null && current.gameObject.activeInHierarchy)
                            {
                                var door = current.GetComponent<EntranceTeleport>();
                                if (door != null)
                                {
                                    try { _onActiveDoor(door); }
                                    catch (Exception ex)
                                    {
                                        Plugin.Log.LogWarning($"[Textures] Door callback error: {ex.GetType().Name}: {ex.Message}");
                                    }
                                }
                            }

                            renderers.Clear();
                            current.GetComponents(renderers);
                            yield return true;

                            for (int i = 0; i < renderers.Count; i++)
                            {
                                if (!scene.IsValid() || !scene.isLoaded || current == null)
                                    break;

                                var r = renderers[i];
                                if (r != null)
                                {
                                    try { _onRenderer(r); }
                                    catch (Exception ex)
                                    {
                                        Plugin.Log.LogWarning($"[Textures] Renderer localization error: {ex.GetType().Name}: {ex.Message}");
                                    }
                                }
                                yield return true;
                            }
                            renderers.Clear();
                        }
                        else
                        {
                            var cursor = stack.Pop();
                            if (cursor.Node != null)
                            {
                                int childCount = cursor.Node.childCount;
                                if (cursor.NextChild > 0 &&
                                    (childCount != cursor.ObservedChildCount ||
                                     cursor.NextChild > childCount ||
                                     !ReferenceEquals(cursor.Node.GetChild(cursor.NextChild - 1), cursor.PreviousChild)))
                                {
                                    // Hierarchy mutated between frames; restart parent scan, visited set skips already-seen subtrees in O(1).
                                    cursor.NextChild = 0;
                                }

                                if (cursor.NextChild < childCount)
                                {
                                    next = cursor.Node.GetChild(cursor.NextChild++);
                                    cursor.PreviousChild = next;
                                    cursor.ObservedChildCount = childCount;
                                    stack.Push(cursor);
                                }
                            }
                            yield return true;
                        }
                    }

                    stack.Clear();
                    yield return true;
                }
            }
        }
        finally
        {
            roots.Clear();
            renderers.Clear();
            stack.Clear();
            visited.Clear();
        }
    }
}
