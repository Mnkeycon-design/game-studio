# Sanjeevani Dash: the fallback game concept

Dec 21, 2026 · @Sarthak palvekar

Sanjeevani Dash is a one-thumb endless flyer where you guide Hanuman through a single night, carrying the herb mountain to Lanka before dawn. It is the backup to Manthan: simpler to build, faster to learn, and a strong fit for a four-week jam.

The player holds to climb and releases to glide, weaving through storm clouds, crags and night birds while collecting glowing herbs. The sky slowly turns from indigo to saffron, and each run ends when the sun rises. Herbs earned in a run are planted in a healing garden on the mountain between runs.

## The pitch in one line

Fly one night, beat the dawn, and grow the mountain garden that heals.

## The story behind it

In the Ramayana’s war at Lanka, Lakshmana is struck down and the physician Sushena says only herbs from a mountain in the Himalayas can save him, and only if they are brought before dawn. Hanuman crosses the sky in a single night. Unable to tell which plants are the right ones, he lifts the whole mountain and carries it back.

Retellings differ on the details, including the mountain’s name (Dronagiri is common), the herbs and what happens on the way. The game keeps to the parts every version shares: one night, a deadline at sunrise, and devotion that makes the impossible task possible.

The four herbs most often named, which the garden uses as its four unlocks:

- Mritasanjivani, which restores life
- Vishalyakarani, which removes wounds
- Sandhanakarani, which joins what is broken
- Suvarnakarani, which restores colour and glow

## Core loop and controls

A run takes about 60 to 90 seconds and uses one thumb in portrait.

1. Hanuman flies right automatically, carrying the mountain.
2. Hold anywhere on screen to climb; release to glide down.
3. Pass through herb trails to fill the Glow meter and score distance.
4. Dodge hazards. A hit slows Hanuman and costs time, it never ends the run.
5. The sky brightens as you fly. When the sun clears the horizon the run ends and the herbs you collected are banked.

The dawn clock is the pressure instead of a death screen. Hitting hazards shortens the night, so careful flying earns a longer run and a higher score. Failing is soft: the summary shows how far the mountain travelled, not a defeat.

## Hazards, pickups and power-ups

Every hazard is part of the night sky or the land, so no character is ever shown as a villain to hit.

| Element | Kind | What it does |
| --- | --- | --- |
| Glowing herb trail | Pickup | Fills the Glow meter and adds to the herbs banked |
| Storm cloud | Hazard | Slows Hanuman and shortens the night |
| Crag and peak | Hazard | Same penalty; shapes the route up and down |
| Night birds | Hazard | Flocks that cross in waves, easy to read |
| Pavan’s gust | Power-up | A short tailwind and speed burst, from Hanuman’s father, the wind god |
| Laghima | Power-up | Tap to shrink for a few seconds and slip through narrow gaps |
| Jambavan’s call | Power-up | A magnet that pulls nearby herbs in |

Hazard waves come from hand-built chunks, 6 to 10 screens long, chosen by a simple difficulty ramp. Chunks are ScriptableObjects so new ones are quick to add.

## Progression: the healing garden

Herbs banked from runs are planted on the mountain in a small terraced garden, in the same warm Gardenscapes-style view as Manthan’s Devaloka. The garden has four terraces, one per herb, each with 2 style choices.

- Planting a terrace gives a lasting bonus, such as a slightly longer night or a stronger magnet.
- Each terrace has three growth stages, so there are about 12 visible steps to unlock in total.
- Nothing is bought with money in the jam build; herbs are the only currency.

This gives players a reason to come back after every run and gives the demo a clear before-and-after: a bare mountain on day one, a flowering one by the end of the month.

## Art direction and respectful handling

The look matches Manthan so both games could share one art pipeline: Indian miniature painting made warm and readable, flat painted layers, jewel tones and gold ornament.

- **Sky:** a vertical gradient from night indigo (#2B2F77) to saffron (#F2A33A) that doubles as the dawn clock.
- **Layers:** stars, far Himalayan ridges, mid clouds, the flying figure and a foreground haze, each drifting at its own speed.
- **Fonts:** Yatra One for titles and Mukta for body text, as in Manthan.

Hanuman is drawn as a dignified, devotional figure, never as a comic animal or a target. He is not shown injured or killed. A missed run ends with sunrise and a quiet summary. Hazards are weather and terrain only. As with Manthan, a cultural reviewer checks the art before the week 2 and final demos, and the credit line reads “Inspired by the Ramayana”.

## Mobile mockups

These four phone screens show how Sanjeevani Dash looks, from left to right: the title screen, a mid-run view with the dawn bar, the run summary when the sun rises, and the herb garden.

&#91;image: Sanjeevani Dash mobile screens: title, gameplay, run summary, herb garden\]

The art is placeholder vector work in the shared palette, and the final Hanuman painting will be done in week 2 and reviewed before the demo.

## Unity build plan

The stack matches Manthan: Unity 6, 2D URP, the Input System, TextMeshPro and Android first. Weeks run Monday to Sunday from 21 Dec.

*Diagram: Four weekly demos take the dash from a grey box to a shipped game (build plan · 4 weeks, 4 demo gates)*

Each week ends in a demo, and the week 2 and final demos also pass the cultural review.

## Manthan or Sanjeevani Dash

Manthan is the recommended pick and Sanjeevani Dash is the safer fallback. Choose Dash if the rhythm timing in Manthan feels too hard to tune by the end of week 1.

|  | Manthan | Sanjeevani Dash |
| --- | --- | --- |
| Genre | Two-lane rhythm tap | One-thumb endless flyer |
| Controls | Tap left and right pads | Hold to climb, release to glide |
| Run length | About 2 to 3 minutes | About 60 to 90 seconds |
| Hook | Card picks every 30 seconds | Beat the dawn, bank herbs |
| Meta | Restore 13 garden slots | Plant 4 terraces |
| Build risk | Audio timing with dspTime | Lower: no audio sync needed |
| Art load | Heavier: cards, 13 Ratnas | Lighter: sky layers, one hero |
| Story fit | Samudra Manthan, a richer cast | Ramayana, one clear scene |

Both games share the art direction, palette and fonts, so the mockups and design system carry over if you switch.
