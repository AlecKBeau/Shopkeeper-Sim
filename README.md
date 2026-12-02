# CS180-Group-Project
CS180 Group Project with Guru Gopinath ggopi002@ucr.edu  Sid Paleja spale009@ucr.edu  Alec Beaulieu abeau010@ucr.edu  Janelle Combs jcomb008@ucr.edu

## Shopkeeper Sim

A 3D pixel-art shop game made in Unity. Customers walk in and ask for an item, and you sell it to them for a good price.
Each customer has their own personality, and an AI running on your computer writes what they say.

## What you need

- **Unity 6** (version `6000.6.3f1`), installed through Unity Hub
- **Python 3.10+**
- **Ollama** to run the AI. On a Mac, install it with `brew install ollama`. Other systems can download it from [ollama.com](https://ollama.com).

## Setup (one time)

```bash
git clone https://github.com/abeau010/Shopkeeper-Sim.git
cd Shopkeeper-Sim

ollama pull llama3.2:3b          # download the AI model

cd AI-server
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
```

Then open the `Shopkeeper-Sim` folder in Unity Hub (**Add > Add project from disk**).

## How to run

1. **Start the AI server.** Open a terminal, leave it running, and keep it open while you play:
   ```bash
   cd AI-server
   source .venv/bin/activate
   python server.py
   ```
   If Ollama isn't already running, start it in another terminal with `ollama serve`.
2. **Start the game.** In Unity, open `Assets/Scenes/MainMenuScene` and press **Play**.
3. Pick a level: **1** for Easy or **2** for Hard.

Customers don't come in if the server isn't running. If Ollama is off, customers still come in, but they use simple backup lines.

## How to play

1. A customer walks in and asks for an item.
2. Grab that item from a shelf, walk up to the customer and press **E**.
3. Pick a price and offer it. If the price is too high, they'll haggle or walk away.
4. When shelves run low, restock them from the supply crate.

**Win:** earn the money target before the timer runs out.
**Lose:** your reputation drops below 20%, or time runs out first. Customers who wait too long or leave unhappy lower your reputation.

| Level | Time | Money target | Customers |
|---|---|---|---|
| Easy | 3 min | $50 | One at a time |
| Hard | 2 min | $75 | Up to 3 at once, arriving 3x faster |

## Controls

| Key | What it does |
|---|---|
| **W A S D** | Move |
| **E** | Pick up an item, or serve a customer |
| **Q** | Put the last item you picked up back on its shelf |
| **Tab** | Show or hide the controls |
| **← →** or **A D** | Lower or raise the price by $1 (in the price picker) |
| **↑ ↓** or **W S** | Raise or lower the price by $5 (in the price picker) |
| **Enter** or **Space** | Offer the price |
| **B** | Ban the customer from the shop |
| **Esc** | Close the menu |

## Running the tests

- **AI server:** run `cd AI-server && pytest -v`. You don't need Ollama for this.
- **Unity:** open **Window > General > Test Runner**, choose **EditMode**, and click **Run All**.

## Project layout

| Folder | What's inside |
|---|---|
| `Assets/Scenes` | The main menu and the store |
| `Assets/Scripts` | Game code (player, shelves, customers, rounds) |
| `Assets/Objects` | Items and customer prefabs |
| `Assets/Sprites` | Pixel art and animations |
| `AI-server` | The Python server that runs the AI customers. See [AI-server/README.md](AI-server/README.md) for more detail. |

## Adding a customer

Add a new entry to `AI-server/characters.py` with a name, personality, the items they like and a `gender` (`"male"`, `"female"` or `"any"`).
The game picks a man or woman sprite to match. To make a new sprite work, set **Sprite Gender** on its prefab's **Customer** component.
