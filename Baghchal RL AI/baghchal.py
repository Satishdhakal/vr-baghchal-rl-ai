"""Bagh-Chal (Tigers and Goats) rules engine.

Board points are indexed 0..24, row-major on a 5x5 grid:

    0 --- 1 --- 2 --- 3 --- 4
    |  \  |  /  |  \  |  /  |
    5 --- 6 --- 7 --- 8 --- 9
    ...

Orthogonal lines connect every neighbour; diagonals exist only at points
where (row + col) is even.
"""

EMPTY, GOAT, TIGER = 0, 1, 2

SIZE = 5
N_POINTS = SIZE * SIZE
TOTAL_GOATS = 20
GOATS_TO_LOSE = 5  # tigers win once this many goats are captured


def _build_adjacency():
    """adj[p] -> {neighbour: (dr, dc)} for every point p."""
    adj = [dict() for _ in range(N_POINTS)]
    for r in range(SIZE):
        for c in range(SIZE):
            p = r * SIZE + c
            steps = [(-1, 0), (1, 0), (0, -1), (0, 1)]
            if (r + c) % 2 == 0:
                steps += [(-1, -1), (-1, 1), (1, -1), (1, 1)]
            for dr, dc in steps:
                nr, nc = r + dr, c + dc
                if 0 <= nr < SIZE and 0 <= nc < SIZE:
                    adj[p][nr * SIZE + nc] = (dr, dc)
    return adj


ADJ = _build_adjacency()


def _build_jumps():
    """jumps[p] -> list of (over, landing) reachable by a straight jump."""
    jumps = [[] for _ in range(N_POINTS)]
    for p in range(N_POINTS):
        for over, (dr, dc) in ADJ[p].items():
            r, c = divmod(over, SIZE)
            lr, lc = r + dr, c + dc
            if not (0 <= lr < SIZE and 0 <= lc < SIZE):
                continue
            land = lr * SIZE + lc
            if land in ADJ[over]:  # the second step must also be a real line
                jumps[p].append((over, land))
    return jumps


JUMPS = _build_jumps()


class Baghchal(object):
    """A game state. Actions are ('place', to) or ('move', frm, to)."""

    def __init__(self):
        self.board = [EMPTY] * N_POINTS
        for corner in (0, 4, 20, 24):
            self.board[corner] = TIGER
        self.goats_in_hand = TOTAL_GOATS
        self.goats_captured = 0
        self.turn = GOAT  # goats move first
        self.moves_played = 0

    def clone(self):
        g = Baghchal.__new__(Baghchal)
        g.board = list(self.board)
        g.goats_in_hand = self.goats_in_hand
        g.goats_captured = self.goats_captured
        g.turn = self.turn
        g.moves_played = self.moves_played
        return g

    # ------------------------------------------------------------------ moves

    def legal_moves(self):
        if self.turn == GOAT:
            return self._goat_moves()
        return self._tiger_moves()

    def _goat_moves(self):
        if self.goats_in_hand > 0:
            # During the placement phase goats may only be dropped.
            return [('place', p) for p in range(N_POINTS) if self.board[p] == EMPTY]
        moves = []
        for p in range(N_POINTS):
            if self.board[p] != GOAT:
                continue
            for n in ADJ[p]:
                if self.board[n] == EMPTY:
                    moves.append(('move', p, n))
        return moves

    def _tiger_moves(self):
        moves = []
        for p in range(N_POINTS):
            if self.board[p] != TIGER:
                continue
            for n in ADJ[p]:
                if self.board[n] == EMPTY:
                    moves.append(('move', p, n))
            for over, land in JUMPS[p]:
                if self.board[over] == GOAT and self.board[land] == EMPTY:
                    moves.append(('move', p, land))
        return moves

    def play(self, move):
        if move[0] == 'place':
            _, to = move
            self.board[to] = GOAT
            self.goats_in_hand -= 1
        else:
            _, frm, to = move
            piece = self.board[frm]
            self.board[frm] = EMPTY
            self.board[to] = piece
            if piece == TIGER:
                # A two-step displacement means a goat was jumped.
                r1, c1 = divmod(frm, SIZE)
                r2, c2 = divmod(to, SIZE)
                if abs(r1 - r2) == 2 or abs(c1 - c2) == 2:
                    over = ((r1 + r2) // 2) * SIZE + (c1 + c2) // 2
                    self.board[over] = EMPTY
                    self.goats_captured += 1
        self.turn = TIGER if self.turn == GOAT else GOAT
        self.moves_played += 1

    # ----------------------------------------------------------------- result

    def winner(self):
        """TIGER, GOAT, or None if the game is still running."""
        if self.goats_captured >= GOATS_TO_LOSE:
            return TIGER
        if not self._tiger_moves():
            return GOAT  # tigers are completely trapped
        if self.turn == GOAT and not self._goat_moves():
            return TIGER  # goats stalemated: treat as a tiger win
        return None

    def is_over(self):
        return self.winner() is not None

    # ------------------------------------------------------------------ state

    def key(self):
        """Hashable state used as the Q-table key."""
        return (bytes(self.board), self.goats_in_hand, self.turn)

    def __str__(self):
        glyph = {EMPTY: '.', GOAT: 'G', TIGER: 'T'}
        lines = ['    ' + ' '.join(str(c) for c in range(SIZE))]
        for r in range(SIZE):
            row = ' '.join(glyph[self.board[r * SIZE + c]] for c in range(SIZE))
            lines.append(' %d  %s' % (r, row))
        lines.append('goats in hand: %d   captured: %d   turn: %s'
                     % (self.goats_in_hand, self.goats_captured,
                        'GOAT' if self.turn == GOAT else 'TIGER'))
        return '\n'.join(lines)


def _build_symmetries():
    """The 8 dihedral maps of the square, as point permutations.

    All of them preserve the parity of (row + col), so the diagonal lines of
    the board survive the transform and the game graph is unchanged.
    """
    def rot(r, c):
        return c, SIZE - 1 - r

    def flip(r, c):
        return r, SIZE - 1 - c

    syms = []
    for mirrored in (False, True):
        for turns in range(4):
            mapping = [0] * N_POINTS
            for p in range(N_POINTS):
                r, c = divmod(p, SIZE)
                if mirrored:
                    r, c = flip(r, c)
                for _ in range(turns):
                    r, c = rot(r, c)
                mapping[p] = r * SIZE + c
            syms.append(mapping)
    return syms


SYMS = _build_symmetries()


def _canonical(self):
    """Return (state_key, mapping) for the smallest symmetric variant.

    `mapping[p]` sends an original point to its point in the canonical view,
    so moves can be rewritten to match the stored state.
    """
    best_board, best_map = None, None
    for mapping in SYMS:
        rotated = [EMPTY] * N_POINTS
        for p in range(N_POINTS):
            rotated[mapping[p]] = self.board[p]
        packed = bytes(rotated)
        if best_board is None or packed < best_board:
            best_board, best_map = packed, mapping
    return (best_board, self.goats_in_hand, self.turn), best_map


def _canon_move(move, mapping):
    if move[0] == 'place':
        return ('place', mapping[move[1]])
    return ('move', mapping[move[1]], mapping[move[2]])


Baghchal.canonical = _canonical
Baghchal.canon_move = staticmethod(_canon_move)
