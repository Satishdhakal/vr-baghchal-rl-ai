"""Every-visit Monte Carlo control with an epsilon-greedy policy.

One Q-table serves both sides: the state key already contains whose turn it
is, so goat entries and tiger entries never collide. States (and the moves
scored in them) are stored in canonical form, so all 8 rotations/reflections
of a position share what the agent learned. After each self-play
episode every visited (state, action) pair is credited with the final result
seen from the mover's own point of view.
"""

import pickle
import random

from baghchal import Baghchal, GOAT, TIGER

MAX_MOVES = 200  # longer games are scored as a draw


class MCAgent(object):
    def __init__(self, epsilon=0.2, gamma=0.95):
        self.q = {}       # (state_key, action) -> average return
        self.counts = {}  # (state_key, action) -> number of visits
        self.epsilon = epsilon
        self.gamma = gamma

    # ---------------------------------------------------------------- policy

    def value(self, key, move):
        return self.q.get((key, move), 0.0)

    def choose(self, game, epsilon=None):
        """Pick a move; ties and unseen actions are broken randomly."""
        eps = self.epsilon if epsilon is None else epsilon
        moves = game.legal_moves()
        if not moves:
            return None
        if random.random() < eps:
            return random.choice(moves)
        key, mapping = game.canonical()
        scored = [(self.value(key, game.canon_move(m, mapping)), m)
                  for m in moves]
        best = max(s for s, _ in scored)
        return random.choice([m for s, m in scored if s == best])

    def update(self, key, move, ret):
        sa = (key, move)
        n = self.counts.get(sa, 0) + 1
        self.counts[sa] = n
        old = self.q.get(sa, 0.0)
        self.q[sa] = old + (ret - old) / n  # incremental sample average

    # -------------------------------------------------------------- training

    def play_episode(self, epsilon=None):
        """Self-play one game; returns (trajectory, winner)."""
        game = Baghchal()
        trajectory = []
        while not game.is_over() and game.moves_played < MAX_MOVES:
            mover = game.turn
            move = self.choose(game, epsilon)
            key, mapping = game.canonical()
            trajectory.append((key, game.canon_move(move, mapping), mover))
            game.play(move)
        return trajectory, game.winner()

    def learn_from(self, trajectory, winner):
        """Walk the game backwards, discounting so quick wins score higher."""
        steps_left = {GOAT: 0, TIGER: 0}
        for key, move, mover in reversed(trajectory):
            if winner is None:
                outcome = 0.0
            else:
                outcome = 1.0 if mover == winner else -1.0
            ret = outcome * (self.gamma ** steps_left[mover])
            steps_left[mover] += 1
            self.update(key, move, ret)

    def train(self, episodes=20000, report_every=2000, final_epsilon=0.05):
        stats = {GOAT: 0, TIGER: 0, None: 0}
        for i in range(1, episodes + 1):
            # Anneal exploration from self.epsilon down to final_epsilon.
            frac = i / float(episodes)
            eps = self.epsilon + (final_epsilon - self.epsilon) * frac
            trajectory, winner = self.play_episode(eps)
            self.learn_from(trajectory, winner)
            stats[winner] += 1
            if report_every and i % report_every == 0:
                print('episode %6d  eps=%.3f  goat %d / tiger %d / draw %d  '
                      'states=%d' % (i, eps, stats[GOAT], stats[TIGER],
                                     stats[None], len(self.q)))
                stats = {GOAT: 0, TIGER: 0, None: 0}

    # ----------------------------------------------------------- persistence

    def save(self, path):
        with open(path, 'wb') as f:
            pickle.dump({'q': self.q, 'counts': self.counts,
                         'gamma': self.gamma}, f)

    @classmethod
    def load(cls, path):
        with open(path, 'rb') as f:
            data = pickle.load(f)
        agent = cls(gamma=data.get('gamma', 0.95))
        agent.q = data['q']
        agent.counts = data['counts']
        return agent
