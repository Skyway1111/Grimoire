# What makes a good magic system

Written after Zaneriss's [How our Game Pursues The Heights of Magic](https://youtu.be/dwPZFuTOPhk), a tour of
Soul Split's spell sandbox. The ideas come from the video; the framing and the disagreements are mine.

## A spell is a verb

A spell earns its place by what it does to the world, not by the colour or size of its damage. The video's test
is the right one: if changing a foe's weakness number would make two spells interchangeable, they were one spell
in two colours. Fire as "red damage, good on plants" fails the test. Fire that explodes, wants close range and
spreads to whatever is touching it passes.

So resistances should be rules, not tables. "Whatever wields an element shrugs it off" and "rock does less to
big, armoured things" are rules a player can predict. "Arcane is weak against humanoids" is a number to memorise.
Soul Split keeps a matchup table on every element, which lets the multicoloured-ball problem back in.

## Count the differences that change a decision

The video calls it degrees of difference: list a spell's traits (speed, cooldown, projectile count, tracking,
status, pierce, movement while casting...) and count how many separate two spells. Three or four is a sidegrade.
Twelve is a new spell.

I'd count a trait only if changing it would change what a player picks somewhere. Visuals and damage type are 2
of the video's 12 for Fireball → Twin Shadows, and by the first rule they count for nothing. The real measure is
how many situations make A right and B wrong, and whether the player can see those situations on the field.

## Give "X but bigger" one home

Dark Souls has 16 attack pyromancies, but they shrink to 6 once the "fireball but bigger" ones are merged. Elden
Ring folds those into one spell you can charge. Put all scaling in one outlet (a charge, an upgrade, a modifier)
and every separate spell has to be genuinely different. Scaling is welcome. A catalogue made of it is not.

Scaling turns into a real choice when a rule makes the number nonlinear. Under flat armour, "twice the hit, half
as often" stops being a wash and becomes the only thing that works.

## Interactions multiply, items add

Soul Split gets about 40 magic types from 7 elements by writing a hybrid for each pairing (Blackfire, Moonlight).
That buys surprises no rule would predict (Moonlight reflects magic), but each hybrid has to be learned on its own.

Reactions driven by state scale better. When bodies and ground carry states (wet, burning, frozen) and essences
act on those states, each new rule multiplies the space, and what the player learns carries over: see water
conduct once and you can use it in every fight after. It is best when one reaction's output feeds another's
input: fire on a puddle makes steam, steam soaks, and a soaked body conducts.

## Setup and payoff

Soul Split's frostbite makes a foe take more ice damage, so the right build mixes appliers with hitters instead of
maxing one thing. The strongest version is a setup spell that does nothing on its own. Its only value comes from
what it is combined with, and combining is the thinking the system should ask for.

## Many uses per spell, many spells per use

- A spell is picked for what it can become, not only for what it is. Branching upgrades that lock each other out
  turn two near-identical base spells into six different ones.
- No playstyle belongs to a single element. Fire has a rarer frostbite-like debuff (Overheated) for players who
  go looking.

## Every cast leaves a mark

A cast should leave something the world reacts to: a status, a puddle, a foe that runs (`fun.md` covers choice and
consequence in general). Limits make choices cost something; four spell slots force a mix of reliable, quick
spells and slow bursts.

## Discovery

The system should keep revealing more of itself. Soul Split hides spells around its world. Finding a rule is worth
more than finding an item: an item adds one option, but a rule changes how you read every option you already have.
Not everyone will find everything, and that's fine.

## Wardwright against this

- It passes the colour test by construction. Essences are verbs, and foes resist by rule: an Emberkin is always
  burning, a Tideborn always wet, and plate takes a flat amount off every hit.
- The mods (Swift, Heavy, Twin, Far, Lasting) are the one home for "X but bigger", and plate is what turns Heavy
  versus Swift into a real decision. A clause takes each once, so scaling can't be stacked past the interactions.
- Water and frost-on-wet are pure setup. Shatter (stone on a frozen body) and Conduct (spark on a wet one) are the
  payoffs.
- The grimoire records laws, not items, so what the player discovers is rules.
- `probe.mjs` measures degrees of difference at the level of whole builds ("how many different ways hold it"). A
  glyph the search never uses is failing the many-uses test, not just waiting to be tuned.
