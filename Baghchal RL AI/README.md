# Bagh-Chal — Monte Carlo RL

A minimal tabular Monte Carlo agent that learns Bagh-Chal (बाघचाल) by self-play.

## Files
- `baghchal.py` — rules: 5x5 point graph (diagonals only where `(row+col)` is
  even), goat placement then movement, tiger steps and jump-captures, win
  conditions, plus 8-fold board symmetry used to canonicalise states.
- `mc_agent.py` — every-visit Monte Carlo control, epsilon-greedy, one Q-table
  shared by both sides (the state key includes whose turn it is).
- `train.py` — self-play training loop, saves `qtable.pkl`.
- `play.py` — play against the agent in the terminal.
- `evaluate.py` — win rates against a random player.

## Use
```
python3 train.py 30000          # ~45s, writes qtable.pkl
python3 evaluate.py qtable.pkl
python3 play.py goat            # you are goats; "play.py tiger" for tigers
```
Moves: `r c` to place a goat, `r1 c1 r2 c2` to move a piece.

## How the learning works
Each self-play game is played to the end, then every visited
(state, action) pair is credited with the final result from the mover's own
point of view, discounted by `gamma ** (moves remaining for that side)` so
faster wins score higher. Q values are running sample averages; the policy is
epsilon-greedy with epsilon annealed from 0.3 to 0.05 over training.

## Known limit
Bagh-Chal has an enormous state space. After 30k games the table holds ~1.4M
state-action pairs, nearly all visited once, so the agent memorises rather than
generalises. Measured results:

| | random baseline | trained agent |
|---|---|---|
| goats win vs random tigers | 1.3% | 1.5% |
| tigers win vs random goats | 98.8% | 99.0% |

Tigers dominate naive goats regardless of learning, so neither number shows
much real skill yet. The next step would be to replace the raw-board table with
an afterstate value function over features (goats captured, tiger mobility,
goats adjacent to tigers), which generalises across positions instead of
memorising them.
