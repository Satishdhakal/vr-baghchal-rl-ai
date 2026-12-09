
# Baghchal VR 

**An AlphaZero-inspired Mixed Reality implementation of Baghchal, the traditional Nepali strategy board game, built with Unity for Meta Quest 3S.**

## Overview

Baghchal VR brings the traditional Nepali strategy board game into Mixed Reality (MR), allowing players to experience the game on a virtual board placed within their physical environment.

The project combines Mixed Reality development with Artificial Intelligence. It features an AI opponent based on the AlphaZero approach, combining deep neural networks, Reinforcement Learning, self-play, and Monte Carlo Tree Search (MCTS) to learn and make strategic decisions.

The goal is to preserve and modernize a traditional Nepali game while exploring the intersection of spatial computing and modern AI techniques.

## Features

### Mixed Reality Gameplay
- Passthrough-based Mixed Reality experience.
- Virtual Baghchal board integrated into the physical environment.
- Spatial board placement and interaction.
- Designed for standalone Meta Quest 3S.

### AlphaZero-Inspired AI
- Deep neural network-based game evaluation.
- Reinforcement Learning through self-play.
- Monte Carlo Tree Search for move exploration and decision-making.
- AI gameplay for both Tiger and Goat players.

### Complete Baghchal Implementation
- Complete implementation of traditional Baghchal rules.
- Tiger and Goat movement mechanics.
- Piece placement and capture mechanics.
- Turn management and win-condition detection.
- Interactive VR gameplay.

## Artificial Intelligence Architecture

The AI opponent follows an AlphaZero-inspired approach.

Instead of relying entirely on handcrafted strategies, the agent improves its gameplay through self-play and neural network training.

The architecture combines three main components:

**1. Deep Neural Network**

The neural network learns to evaluate game positions and estimate promising moves through policy and value predictions.

**2. Monte Carlo Tree Search (MCTS)**

MCTS explores possible future game states using the neural network's predictions to guide search and evaluate candidate moves.

**3. Self-Play Reinforcement Learning**

The agent plays games against itself, generating experience that is used to improve the neural network over successive training iterations.

This creates an iterative learning process where the AI progressively develops stronger strategies.

## Technology Stack

| Technology | Purpose |
|---|---|
| Unity | VR/MR game development |
| C# | Game logic and interactions |
| Meta XR SDK | Meta Quest integration |
| OpenXR | XR platform support |
| Passthrough API | Mixed Reality functionality |
| Deep Neural Networks | Game policy and position evaluation |
| Reinforcement Learning | AI training through self-play |
| Monte Carlo Tree Search | Strategic game search |
| Meta Quest 3S | Target hardware |

## Game Description

Baghchal, also known as the Tigers and Goats game, is a traditional two-player asymmetric strategy game from Nepal.

The game features:
- **4 Tigers:** Attempt to capture goats.
- **20 Goats:** Attempt to immobilize the tigers.

### Rules

1. The game starts with four tigers positioned at the corners of the board.
2. The goat player places 20 goats onto the board.
3. Tigers can move along connected lines.
4. Tigers capture goats by jumping over them into an empty connected position.
5. Once all goats have been placed, goats can also move.
6. Tigers win by capturing five goats.
7. Goats win by immobilizing all four tigers.

## Screenshots and Demo

<img width="725" height="406" alt="image" src="https://github.com/user-attachments/assets/aeddbae1-f5be-495e-ae28-84083dd05090" />
<img width="722" height="408" alt="image" src="https://github.com/user-attachments/assets/c729652e-04d9-496f-88ec-e87b9cd13b32" />
<img width="729" height="418" alt="image" src="https://github.com/user-attachments/assets/c84ea68d-ae2c-4625-bfcd-7872dcbc6c87" />


## Installation

### Requirements
- Unity (compatible project version)
- Meta Quest 3S
- Meta XR SDK
- Android Build Support for Unity

### Setup

1. Clone this repository.
2. Open the project using Unity Hub.
3. Install or configure the required Meta XR packages.
4. Configure the Android build settings.
5. Connect your Meta Quest 3S.
6. Build and deploy the application.

## Project Status

**Completed**

The core Mixed Reality gameplay, Baghchal game mechanics, and AlphaZero-inspired AI opponent have been implemented.

## License

See the repository's license file for usage and distribution terms.

---

Developed to bring a traditional Nepali strategy game into Mixed Reality while exploring modern Artificial Intelligence. 🇳🇵
