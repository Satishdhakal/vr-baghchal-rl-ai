using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ─── Game State ──────────────────────────────────────────────────────────────
public enum GamePhase { GoatPlacement, Movement, TigerWin, GoatWin }
public enum TurnSide  { Goat, Tiger }

/// <summary>
/// Central controller for the Baghchal VR board game.
/// Attach to the BoardRoot GameObject. Assign tigerPrefab and goatPrefab
/// (drag Tiger.fbx / Goat.fbx into the fields).
/// </summary>
public class BoardManager : MonoBehaviour
{
    public static BoardManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Prefabs")]
    public GameObject tigerPrefab;
    public GameObject goatPrefab;

    [Header("Scene References")]
    [Tooltip("The GoatReserve GameObject — new goats spawn here")]
    public Transform goatReserve;

    [Header("Rules")]
    [Tooltip("World-space radius within which a released piece snaps to the nearest node")]
    public float snapRadius = 0.06f;

    [Tooltip("Seconds the AI waits before moving a tiger")]
    public float tigerAiDelay = 1.2f;

    // ── Runtime State ─────────────────────────────────────────────────────────
    private BaghchalNode[] _nodes = new BaghchalNode[25];
    private List<BaghchalPiece> _tigers = new();
    private List<BaghchalPiece> _goats  = new();

    private BaghchalPiece _activeGoat; // goat currently waiting to be placed by VR player

    private GamePhase _phase = GamePhase.GoatPlacement;
    private TurnSide  _turn  = TurnSide.Goat;

    private int _goatsPlaced   = 0;
    private int _goatsCaptured = 0;

    const int TotalGoats      = 20;
    const int CaptureWinCount = 5;

    // ─────────────────────────────────────────────────────────────────────────
    void Awake() => Instance = this;

    void Start()
    {
        CollectAndInitNodes();
        BuildAdjacency();
        PlaceTigersAtCorners();
        InitNodeHighlights();
        SpawnNextGoat();
    }

    // ── Node Setup ────────────────────────────────────────────────────────────

    void CollectAndInitNodes()
    {
        // Find all GameObjects named Node_00 … Node_24 anywhere in the scene
        for (int i = 0; i < 25; i++)
        {
            string nodeName = $"Node_{i:D2}";
            var go = GameObject.Find(nodeName);
            if (go == null) { Debug.LogWarning($"[Baghchal] Missing {nodeName}"); continue; }

            var node = go.GetComponent<BaghchalNode>();
            if (node == null) node = go.AddComponent<BaghchalNode>();
            node.Init(i);
            _nodes[i] = node;
        }

        // Auto-compute snap radius from neighbour distance if not overridden in Inspector
        if (_nodes[0] != null && _nodes[1] != null)
        {
            float d = Vector3.Distance(_nodes[0].transform.position, _nodes[1].transform.position);
            snapRadius = d * 0.55f;
        }
    }

    void BuildAdjacency()
    {
        for (int i = 0; i < 25; i++)
        {
            if (_nodes[i] == null) continue;
            int c = i % 5, r = i / 5;

            AddNeighbour(i, c + 1, r);
            AddNeighbour(i, c - 1, r);
            AddNeighbour(i, c, r + 1);
            AddNeighbour(i, c, r - 1);

            // Diagonal connections only where (col + row) is even
            if ((c + r) % 2 == 0)
            {
                AddNeighbour(i, c + 1, r + 1);
                AddNeighbour(i, c - 1, r + 1);
                AddNeighbour(i, c + 1, r - 1);
                AddNeighbour(i, c - 1, r - 1);
            }
        }
    }

    void AddNeighbour(int fromIdx, int tc, int tr)
    {
        if (tc < 0 || tc > 4 || tr < 0 || tr > 4) return;
        var to = _nodes[tr * 5 + tc];
        if (to != null) _nodes[fromIdx].neighbors.Add(to);
    }

    void InitNodeHighlights()
    {
        foreach (var n in _nodes) n?.BuildHighlight();
    }

    // ── Tiger Placement ───────────────────────────────────────────────────────

    void PlaceTigersAtCorners()
    {
        foreach (int idx in new[] { 0, 4, 20, 24 })
        {
            if (_nodes[idx] == null) continue;
            var go    = Instantiate(tigerPrefab);
            var piece = EnsurePiece(go, PieceType.Tiger);
            piece.PlaceOnNode(_nodes[idx]);
            piece.SetInteractable(false); // AI controls tigers
            _tigers.Add(piece);
        }
    }

    // ── Goat Spawning ─────────────────────────────────────────────────────────

    void SpawnNextGoat()
    {
        if (_goatsPlaced >= TotalGoats) return;

        Vector3 pos = goatReserve != null
            ? goatReserve.position + Vector3.up * 0.05f
            : transform.position + Vector3.up * 0.1f;

        var go    = Instantiate(goatPrefab, pos, Quaternion.identity);
        var piece = EnsurePiece(go, PieceType.Goat);
        piece.SetInteractable(true);
        _goats.Add(piece);
        _activeGoat = piece;
    }

    // Adds BaghchalPiece if missing, sets type
    static BaghchalPiece EnsurePiece(GameObject go, PieceType type)
    {
        var piece = go.GetComponent<BaghchalPiece>();
        if (piece == null) piece = go.AddComponent<BaghchalPiece>();
        piece.pieceType = type;
        return piece;
    }

    // ── VR Interaction Callbacks ──────────────────────────────────────────────

    public void OnPieceGrabbed(BaghchalPiece piece)
    {
        ClearAllHighlights();

        if (piece.pieceType == PieceType.Goat)
        {
            if (_phase == GamePhase.GoatPlacement && _turn == TurnSide.Goat)
                HighlightEmptyNodes(Color.green);
            else if (_phase == GamePhase.Movement && _turn == TurnSide.Goat)
                HighlightGoatMoves(piece, Color.green);
        }
    }

    public void OnPieceReleased(BaghchalPiece piece)
    {
        ClearAllHighlights();

        if (piece.pieceType == PieceType.Goat)
            HandleGoatDrop(piece);
        // Tigers are AI-only; player cannot drop a tiger
    }

    // ── Goat Drop Logic ───────────────────────────────────────────────────────

    void HandleGoatDrop(BaghchalPiece goat)
    {
        BaghchalNode target = NearestEmptyNode(goat.transform.position);

        if (target == null) { goat.ReturnHome(); return; }

        if (_phase == GamePhase.GoatPlacement && _turn == TurnSide.Goat)
        {
            PlaceGoat(goat, target);
        }
        else if (_phase == GamePhase.Movement && _turn == TurnSide.Goat)
        {
            MoveGoat(goat, target);
        }
        else
        {
            goat.ReturnHome();
        }
    }

    void PlaceGoat(BaghchalPiece goat, BaghchalNode target)
    {
        goat.PlaceOnNode(target);
        goat.SetInteractable(false); // locked in place until movement phase
        _activeGoat = null;
        _goatsPlaced++;

        if (_goatsPlaced >= TotalGoats)
        {
            _phase = GamePhase.Movement;
            EnableAllGoatInteraction(true);
            Debug.Log("[Baghchal] All 20 goats placed — movement phase begins.");
        }

        SwitchToTigerTurn();
    }

    void MoveGoat(BaghchalPiece goat, BaghchalNode target)
    {
        if (goat.currentNode == null ||
            !goat.currentNode.neighbors.Contains(target) ||
            !target.IsEmpty)
        {
            goat.ReturnHome();
            return;
        }

        goat.PlaceOnNode(target);
        SwitchToTigerTurn();
    }

    // ── Turn Management ───────────────────────────────────────────────────────

    void SwitchToTigerTurn()
    {
        _turn = TurnSide.Tiger;
        EnableAllGoatInteraction(false);
        StartCoroutine(RunTigerAI());
    }

    IEnumerator RunTigerAI()
    {
        yield return new WaitForSeconds(tigerAiDelay);

        ExecuteTigerAI();

        if (_phase == GamePhase.TigerWin || _phase == GamePhase.GoatWin) yield break;

        _turn = TurnSide.Goat;

        if (_phase == GamePhase.GoatPlacement)
        {
            SpawnNextGoat(); // let player place next goat
        }
        else
        {
            EnableAllGoatInteraction(true);
            CheckGoatTrapWin();
        }
    }

    // ── Tiger AI ─────────────────────────────────────────────────────────────

    void ExecuteTigerAI()
    {
        // 1. Prioritise captures
        foreach (var tiger in _tigers)
        {
            if (tiger?.currentNode == null) continue;
            if (TryCapture(tiger)) return;
        }

        // 2. Otherwise pick any valid move (simple greedy: prefer moves toward goats)
        var moves = new List<(BaghchalPiece tiger, BaghchalNode to)>();
        foreach (var tiger in _tigers)
        {
            if (tiger?.currentNode == null) continue;
            foreach (var n in tiger.currentNode.neighbors)
                if (n.IsEmpty) moves.Add((tiger, n));
        }

        if (moves.Count == 0)
        {
            _phase = GamePhase.GoatWin;
            Debug.Log("[Baghchal] Goats win — all tigers are trapped!");
            return;
        }

        // Pick move that brings a tiger closest to any goat
        (BaghchalPiece bestTiger, BaghchalNode bestNode) = moves[0];
        float bestScore = float.MaxValue;
        foreach (var (t, n) in moves)
        {
            float minDist = float.MaxValue;
            foreach (var g in _goats)
            {
                if (g?.currentNode == null) continue;
                float d = Vector3.Distance(n.transform.position, g.currentNode.transform.position);
                if (d < minDist) minDist = d;
            }
            if (minDist < bestScore) { bestScore = minDist; bestTiger = t; bestNode = n; }
        }

        bestTiger.PlaceOnNode(bestNode);
    }

    bool TryCapture(BaghchalPiece tiger)
    {
        BaghchalNode from = tiger.currentNode;
        foreach (var mid in from.neighbors)
        {
            if (mid.occupant == null || mid.occupant.pieceType != PieceType.Goat) continue;

            int dc = mid.col - from.col;
            int dr = mid.row - from.row;
            int tc = mid.col + dc;
            int tr = mid.row + dr;
            if (tc < 0 || tc > 4 || tr < 0 || tr > 4) continue;

            var landing = _nodes[tr * 5 + tc];
            if (landing == null || !landing.IsEmpty) continue;
            if (!mid.neighbors.Contains(landing)) continue;

            // Valid capture
            RemoveGoat(mid.occupant);
            tiger.PlaceOnNode(landing);
            _goatsCaptured++;
            Debug.Log($"[Baghchal] Tiger captured a goat! Total: {_goatsCaptured}");

            if (_goatsCaptured >= CaptureWinCount)
            {
                _phase = GamePhase.TigerWin;
                Debug.Log("[Baghchal] Tigers win — 5 goats captured!");
            }
            return true;
        }
        return false;
    }

    void RemoveGoat(BaghchalPiece goat)
    {
        if (goat.currentNode != null) goat.currentNode.occupant = null;
        _goats.Remove(goat);
        Destroy(goat.gameObject);
    }

    // ── Win Checks ────────────────────────────────────────────────────────────

    void CheckGoatTrapWin()
    {
        bool tigerCanMove = false;
        foreach (var tiger in _tigers)
        {
            if (tiger?.currentNode == null) continue;
            foreach (var n in tiger.currentNode.neighbors)
                if (n.IsEmpty) { tigerCanMove = true; break; }
            if (tigerCanMove) break;

            // Check capture moves
            foreach (var mid in tiger.currentNode.neighbors)
            {
                if (mid.occupant?.pieceType != PieceType.Goat) continue;
                int dc = mid.col - tiger.currentNode.col;
                int dr = mid.row - tiger.currentNode.row;
                int tc = mid.col + dc, tr = mid.row + dr;
                if (tc < 0 || tc > 4 || tr < 0 || tr > 4) continue;
                var land = _nodes[tr * 5 + tc];
                if (land != null && land.IsEmpty && mid.neighbors.Contains(land))
                { tigerCanMove = true; break; }
            }
            if (tigerCanMove) break;
        }

        if (!tigerCanMove)
        {
            _phase = GamePhase.GoatWin;
            Debug.Log("[Baghchal] Goats win — all tigers are trapped!");
        }
    }

    // ── Highlight Helpers ─────────────────────────────────────────────────────

    void HighlightEmptyNodes(Color c)
    {
        foreach (var n in _nodes)
            if (n != null && n.IsEmpty) n.ShowHighlight(true, c);
    }

    void HighlightGoatMoves(BaghchalPiece goat, Color c)
    {
        if (goat.currentNode == null) return;
        foreach (var n in goat.currentNode.neighbors)
            if (n.IsEmpty) n.ShowHighlight(true, c);
    }

    void ClearAllHighlights()
    {
        foreach (var n in _nodes) n?.ShowHighlight(false);
    }

    // ── Interaction Helpers ───────────────────────────────────────────────────

    void EnableAllGoatInteraction(bool on)
    {
        foreach (var g in _goats)
            if (g != null && g.currentNode != null) // only placed goats
                g.SetInteractable(on);
        if (_activeGoat != null) _activeGoat.SetInteractable(on);
    }

    BaghchalNode NearestEmptyNode(Vector3 worldPos)
    {
        BaghchalNode best = null;
        float bestDist = snapRadius;
        foreach (var n in _nodes)
        {
            if (n == null || !n.IsEmpty) continue;
            float d = Vector3.Distance(worldPos, n.transform.position);
            if (d < bestDist) { bestDist = d; best = n; }
        }
        return best;
    }
}
