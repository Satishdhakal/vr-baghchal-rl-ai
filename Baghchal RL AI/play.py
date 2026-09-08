"""Play Bagh-Chal against the trained agent from the terminal.

    python3 play.py goat    # you are the goats, AI plays tigers
    python3 play.py tiger   # you are the tigers, AI plays goats

Enter moves as a point "r c" while placing goats, or "r1 c1 r2 c2" to move a
piece from one point to another.
"""

import sys

from baghchal import Baghchal, GOAT, TIGER, SIZE
from mc_agent import MCAgent, MAX_MOVES


def describe(move):
    if move[0] == 'place':
        return 'place at %d,%d' % divmod(move[1], SIZE)
    return 'move %d,%d -> %d,%d' % (divmod(move[1], SIZE) + divmod(move[2], SIZE))


def parse(text, game):
    nums = text.replace(',', ' ').split()
    try:
        nums = [int(n) for n in nums]
    except ValueError:
        return None
    if len(nums) == 2 and game.turn == GOAT and game.goats_in_hand > 0:
        return ('place', nums[0] * SIZE + nums[1])
    if len(nums) == 4:
        return ('move', nums[0] * SIZE + nums[1], nums[2] * SIZE + nums[3])
    return None


def main():
    side = sys.argv[1].lower() if len(sys.argv) > 1 else 'goat'
    path = sys.argv[2] if len(sys.argv) > 2 else 'qtable.pkl'
    human = GOAT if side.startswith('g') else TIGER

    try:
        agent = MCAgent.load(path)
    except IOError:
        print('No %s found - run "python3 train.py" first. '
              'Playing with an untrained (random) agent.' % path)
        agent = MCAgent()

    game = Baghchal()
    while not game.is_over() and game.moves_played < MAX_MOVES:
        print('\n' + str(game))
        if game.turn == human:
            legal = game.legal_moves()
            move = None
            while move not in legal:
                if move is not None:
                    print('Illegal move. Try again.')
                try:
                    move = parse(raw_input('your move: '), game)  # noqa: F821
                except NameError:
                    move = parse(input('your move: '), game)
                except (EOFError, KeyboardInterrupt):
                    print('\nbye')
                    return
        else:
            move = agent.choose(game, epsilon=0.0)
            print('AI plays: %s' % describe(move))
        game.play(move)

    print('\n' + str(game))
    winner = game.winner()
    if winner is None:
        print('Draw (move limit reached).')
    else:
        name = 'GOATS' if winner == GOAT else 'TIGERS'
        print('%s win.' % name)
        print('You %s.' % ('win' if winner == human else 'lose'))


if __name__ == '__main__':
    main()
