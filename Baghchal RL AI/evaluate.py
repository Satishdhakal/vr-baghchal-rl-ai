"""Measure the trained agent against a random player on both sides."""

import random
import sys

from baghchal import Baghchal, GOAT, TIGER
from mc_agent import MCAgent, MAX_MOVES


def match(agent, agent_side, games=200):
    score = {'win': 0, 'loss': 0, 'draw': 0}
    for _ in range(games):
        game = Baghchal()
        while not game.is_over() and game.moves_played < MAX_MOVES:
            if game.turn == agent_side:
                move = agent.choose(game, epsilon=0.0)
            else:
                move = random.choice(game.legal_moves())
            game.play(move)
        winner = game.winner()
        if winner is None:
            score['draw'] += 1
        elif winner == agent_side:
            score['win'] += 1
        else:
            score['loss'] += 1
    return score


if __name__ == '__main__':
    path = sys.argv[1] if len(sys.argv) > 1 else 'qtable.pkl'
    games = int(sys.argv[2]) if len(sys.argv) > 2 else 200
    agent = MCAgent.load(path)
    for side, name in ((GOAT, 'goats'), (TIGER, 'tigers')):
        s = match(agent, side, games)
        print('agent as %-6s vs random: %d wins / %d losses / %d draws'
              % (name, s['win'], s['loss'], s['draw']))
