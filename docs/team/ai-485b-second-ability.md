# AI-485b: the support unit's ability after one tap on ARMY

2026-12-28, branch `c/ai-485b-second-ability` from `int/heroes`. Interface only.

## Done

- With two different unit abilities selected, the hero's stays in slot 1 and a second one takes the card's empty last place: a support unit's (Mend, Raise the Fallen) before another soldier's (Shield Wall, Steady Aim). RALLY HERE stays where it was. One ability: nothing changes.
- A replacement hero keeps slot 1 although it is last in the army.
- One tap casts for one ready unit of that ability.

## Where the last place is taken

- Workers selected with the army: the last place holds the tab button, so the second ability takes RALLY HERE's place.
- An own Transport: BOARD keeps its place and the ability takes the last one, so RALLY HERE is not shown.
- Both at once: no place; the second ability is not shown.

## Human and Orc

No Human or Orc kind has a unit ability, so their hero signature and skill row hide nothing. The skill row is not part of the card.
