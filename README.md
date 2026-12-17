# Bloom Shop: Almaty

A cozy 2D flower shop game made in Unity 6 for the **Unity Game Engine 1** course (Fall 2026, KBTU).
Solo project by **Yergaliyeva Nazira**.

You run a small flower shop in Almaty. Customers queue at the counter: some show what they want,
others describe it in words ("Something red to say I love you"). Build the right bouquet before
they run out of patience, earn coins, buy upgrades and grow from a stall at the **Green Bazaar**
to a shop on **Arbat** and a boutique on **Dostyk**.

## How to play
| Action | Control |
|---|---|
| Add a flower to the bouquet | Click a flower tile at the bottom |
| Choose wrapping paper (Arbat and Dostyk) | Click a paper tile on the left; click again to remove |
| Give the bouquet to a customer | Click the customer or their speech bubble |
| Start the bouquet again | **Clear** |
| Pause | **Esc** or the pause button |

- A day lasts ~90 seconds; after it you see a summary, can buy **upgrades** and travel on the **map**.
- Correct bouquets pay more for bigger orders, fast service (tips), riddles and wrapping.
- Wrong or late bouquets lower the shop rating.
- Progress is saved automatically (day, coins, rating, upgrades, locations).

## Features
- Customer queue (1–3 customers at once), riddle orders, wrapping paper
- 3 locations as ScriptableObjects with a map to buy and revisit them
- 6 flowers, 6 customer types (hurried, VIP...), upgrades for patience and pay
- Main menu with Continue / New Game, settings for music, sounds and fullscreen
- JSON save system, pause menu, end-of-day summary

## Project structure
```
Assets/
  Audio/      music and sound effects
  Data/       locations and riddles (ScriptableObjects)
  Prefabs/    FlowerIcon
  Scenes/     MainMenu, Shop
  Scripts/    game code
  Sprites/    Environment, Customers, Flowers, UI, Wrapping
```

## Credits
- Code and game design: Yergaliyeva Nazira
- Art (backgrounds, characters, icons): generated with AI (ChatGPT, Gemini) and edited by the author
- Music and sound effects: see `Assets/Audio` (free sources)

## Testing
In the Unity editor **M** gives +500 coins (keys are set in `InputSystem_Actions`, map *Shop*). **New Game** in the main menu starts from day 1.
