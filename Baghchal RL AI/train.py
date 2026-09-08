"""Train the Monte Carlo agent by self-play and save the Q-table."""

import sys

from mc_agent import MCAgent

if __name__ == '__main__':
    episodes = int(sys.argv[1]) if len(sys.argv) > 1 else 20000
    out = sys.argv[2] if len(sys.argv) > 2 else 'qtable.pkl'

    agent = MCAgent(epsilon=0.3)
    agent.train(episodes=episodes)
    agent.save(out)
    print('saved %d state-action values to %s' % (len(agent.q), out))
