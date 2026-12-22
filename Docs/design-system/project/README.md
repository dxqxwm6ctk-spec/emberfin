# Emberfin

The ocean has gone dark. You are a small fish that eats light. Every screen follows from that: the world is deep blue, and anything that glows means something.

## Light is the interface

- **Lume** (`lume`) is the player's light: growth, selection, prey that is safe to eat.
- **Ember** (`ember`) is reward: pearls, Bloom, and the one primary action on a screen.
- **Threat** (`threat`) is danger only. If red is on screen, something can hurt you.
- Never put two `ember` buttons on one screen. Never use `threat` for decoration.

Colour is never the only signal. Edible fish are smaller and swim away; predators are larger and turn to face you.

## Layout

Landscape, designed at 1920 x 1080 and scaled by height. HUD stays inside `space-4` plus the device safe area. The left half belongs to the movement thumb and the lower right to the dash thumb, so no information sits there. Every control is at least `tap` tall.

Panels are `trench` at 88% opacity over the live sea. The water keeps moving behind every menu. No borders on panels; depth comes from the scrim.

## Voice

Short, calm, a little awed. Name the thing, then say what it does.

- Mutation: "Lantern heart. Your glow reaches further."
- Death: "Your light went out." Never "Game over" or "You failed".
- Reward: "+40 pearls". No exclamation marks.

## Type

Lumivore Display (Inter ExtraBold at display optical size) for names, moments and actions. Lumivore Text (Inter SemiBold) for everything read. Sentence case everywhere. Both are cut from Inter, SIL Open Font License 1.1.

## Icon

The hero, face to face with a morsel of light. Use the supplied square PNG and let the store round the corners. Do not add text, a badge or a frame.

## Motion

Light arrives fast and leaves slowly: 120 ms in, 450 ms out. Cards rise 40 px as they appear. With reduced motion on, elements only fade.
