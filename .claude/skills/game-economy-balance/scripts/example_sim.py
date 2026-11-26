#!/usr/bin/env python3
"""Teaching rig: a toy dueling CCG with bots; writes JSONL with the row schema of the measured loop.

Use it to run the whole "baseline -> hypothesis -> re-measurement" loop in a minute, and as a
template for your own simulator. The rules are deliberately simple, the balance deliberately imperfect.

Usage:
  python example_sim.py --games 4000 --seed-from 1 > runs/before.jsonl
  python example_sim.py --games 4000 --seed-from 1 --coin > runs/after.jsonl     # hypothesis: the coin
  python design_metrics.py runs/before.jsonl --rate win --rate comeback --num turns \
      --by went_first --by pick --by pick,opp_pick --by bot --meta sim=example --out metrics/before.json

Rules: 20 health, a 20-card deck, opening hand 4, draw 1 per turn, mana = your own turn number (up to 8).
An empty deck means fatigue: 1, 2, 3... damage for each missed draw. A creature attacks from its owner's
next turn after being played. The attacker is blocked by the defender's largest free creature that
survives the hit or kills the attacker; otherwise the hit goes face. "Bolt" hits a creature or face.
Turn 50 is a draw (win=false for both).

The baseline is deliberately skewed: the first player wins about 70%. The worked example of the loop
is in SKILL.md, "Worked example".
--coin: the second player takes +1 card and once gets +1 mana (like the one-shot mana coin
some digital card games give the second player).
--decks-file: decks from JSON (template: --dump-decks > decks.json). A balance hypothesis is an edit of
this file, as in a real pipeline: change the data, not the code.

One JSONL row per player per match: match, seed, pick and opp_pick (decks), bot, opp_bot, went_first, win,
draw, turns, comeback (won while behind on health after match turn 8 - 4 turns each),
dead_cards (cards left in hand at the end). Exit code: 0 success, 2 input error.
"""

import argparse
import io
import json
import random
import sys
from collections import Counter

# (cost, attack, health) for creatures; (cost, damage, None) for bolts
DECKS = {
    "aggro":    [(1, 2, 1)] * 6 + [(2, 2, 3)] * 6 + [(3, 4, 3)] * 4 + [(2, 3, None)] * 4,
    "midrange": [(2, 2, 3)] * 4 + [(3, 3, 3)] * 5 + [(4, 4, 4)] * 5 + [(5, 5, 4)] * 2 + [(2, 3, None)] * 4,
    "control":  [(1, 2, None)] * 4 + [(3, 4, None)] * 4 + [(2, 1, 4)] * 4 + [(5, 4, 5)] * 4 + [(6, 6, 6)] * 4,
}
START_HP, HAND, MAX_MANA, TURN_LIMIT = 20, 4, 8, 50


def is_int(value, low):
    return isinstance(value, int) and not isinstance(value, bool) and value >= low


def load_decks(path):
    """Decks from JSON: {"aggro": [{"cost": 1, "power": 1, "health": 1, "count": 4}, ...]}; health null means a bolt."""
    try:
        with open(path, encoding="utf-8-sig") as stream:
            raw = json.load(stream)
    except (OSError, ValueError) as err:
        raise SystemExit(f"error: {path}: {err}")
    if not isinstance(raw, dict) or not raw:
        raise SystemExit(f"error: {path}: expected an object of deck name -> list of cards")
    decks = {}
    for name, cards in raw.items():
        if not isinstance(cards, list):
            raise SystemExit(f"error: {path}: {name}: expected a list of cards")
        deck = []
        for card in cards:
            ok = (isinstance(card, dict) and is_int(card.get("cost"), 0) and is_int(card.get("power"), 0)
                  and is_int(card.get("count"), 0)
                  and (card.get("health") is None or is_int(card.get("health"), 1)))
            if not ok:
                raise SystemExit(f"error: {path}: {name}: card needs integer cost >= 0, power >= 0, count >= 0 "
                                 f"and health >= 1 or null, got {card!r}")
            deck += [(card["cost"], card["power"], card.get("health"))] * card["count"]
        if not deck:
            raise SystemExit(f"error: {path}: {name}: deck is empty")
        decks[name] = deck
    return decks


def dump_decks(decks):
    return {name: [{"cost": c, "power": p, "health": h, "count": n} for (c, p, h), n in Counter(cards).items()]
            for name, cards in decks.items()}


class Player:
    def __init__(self, deck_name, cards, bot, rng):
        self.deck_name, self.bot = deck_name, bot
        self.library = list(cards)
        rng.shuffle(self.library)
        self.hand, self.board, self.hp, self.turns, self.coin, self.fatigue = [], [], START_HP, 0, 0, 0

    def draw(self, count=1):
        for _ in range(count):
            if self.library:
                self.hand.append(self.library.pop())
            else:
                self.fatigue += 1
                self.hp -= self.fatigue


def cast(player, enemy, card, rng, smart):
    _, power, health = card
    player.hand.remove(card)
    if health is not None:
        player.board.append([power, health, False])  # third element: ready to attack
        return
    killable = [u for u in enemy.board if u[1] <= power]
    if smart:
        lethal = enemy.hp <= power
        target = None if lethal or not killable else max(killable, key=lambda u: u[0])
    else:
        target = rng.choice(enemy.board + [None])
    if target is None:
        enemy.hp -= power
    else:
        target[1] -= power
        enemy.board[:] = [u for u in enemy.board if u[1] > 0]


def play_cards(player, enemy, rng):
    mana = min(player.turns, MAX_MANA) + player.coin
    smart = player.bot == "greedy"
    while True:
        affordable = [c for c in player.hand if c[0] <= mana]
        if not affordable:
            break
        card = max(affordable, key=lambda c: c[0]) if smart else rng.choice(affordable)
        if not smart and rng.random() < 0.2:
            break  # the random bot sometimes just does not spend mana
        if player.coin and card[0] > mana - player.coin:
            player.coin = 0  # the coin is spent only if the card is unaffordable without it
        mana -= card[0]
        cast(player, enemy, card, rng, smart)
        if enemy.hp <= 0:
            return


def attack(player, enemy):
    blockers = sorted(enemy.board, key=lambda u: -u[0])
    for unit in player.board:
        if not unit[2]:
            continue
        useful = [b for b in blockers if b[1] > unit[0] or b[0] >= unit[1]]
        if useful:
            blocker = useful[0]
            blockers.remove(blocker)
            blocker[1] -= unit[0]
            unit[1] -= blocker[0]
        else:
            enemy.hp -= unit[0]
    player.board[:] = [u for u in player.board if u[1] > 0]
    enemy.board[:] = [u for u in enemy.board if u[1] > 0]


def play_match(match, seed, decks, bots, coin):
    rng = random.Random(seed)
    names = sorted(decks)
    first_deck, first_bot = rng.choice(names), rng.choice(bots)
    second_deck, second_bot = rng.choice(names), rng.choice(bots)
    first = Player(first_deck, decks[first_deck], first_bot, rng)
    second = Player(second_deck, decks[second_deck], second_bot, rng)
    first.draw(HAND)
    second.draw(HAND + (1 if coin else 0))
    second.coin = 1 if coin else 0
    hp_after_4, turn = None, 0
    order = [first, second]
    for turn in range(1, TURN_LIMIT + 1):
        active, other = order[(turn - 1) % 2], order[turn % 2]
        active.turns += 1
        active.draw()
        if active.hp <= 0:  # fatigue killed the player before they acted
            winner = other
            break
        for unit in active.board:
            unit[2] = True  # creatures that survived the opponent's turn are ready to attack
        play_cards(active, other, rng)
        if other.hp > 0:
            attack(active, other)
        if turn == 8:
            hp_after_4 = (first.hp, second.hp)
        if other.hp <= 0:
            winner = active
            break
    else:
        winner = None
    rows = []
    for me, opp, went_first in ((first, second, True), (second, first, False)):
        won = winner is me
        behind = hp_after_4 is not None and (hp_after_4[0] < hp_after_4[1]) == went_first \
            and hp_after_4[0] != hp_after_4[1]
        rows.append({"match": match, "seed": seed, "pick": me.deck_name, "opp_pick": opp.deck_name,
                     "bot": me.bot, "opp_bot": opp.bot, "went_first": went_first, "win": won,
                     "draw": winner is None, "turns": turn, "comeback": won and behind,
                     "dead_cards": len(me.hand)})
    return rows


def main(argv=None):
    parser = argparse.ArgumentParser(description="Toy card game simulator that writes JSONL for design_metrics.py.")
    parser.add_argument("--games", type=int, default=2000)
    parser.add_argument("--seed-from", type=int, default=1, help="match i uses seed seed_from + i")
    parser.add_argument("--decks", help="comma-separated deck pool (default: all decks)")
    parser.add_argument("--decks-file", help="JSON with deck lists; a hypothesis is an edit of this file")
    parser.add_argument("--dump-decks", action="store_true", help="print the built-in decks as JSON and exit")
    parser.add_argument("--bots", default="greedy", help="comma-separated bots per side: greedy, random")
    parser.add_argument("--coin", action="store_true", help="hypothesis: second player gets +1 card and a one-time +1 mana")
    args = parser.parse_args(argv)
    if args.dump_decks:
        print(json.dumps(dump_decks(DECKS), indent=1))
        return 0
    library = load_decks(args.decks_file) if args.decks_file else DECKS
    names = [d.strip() for d in args.decks.split(",") if d.strip()] if args.decks else list(library)
    bots = [b.strip() for b in args.bots.split(",") if b.strip()]
    unknown = [d for d in names if d not in library] + [b for b in bots if b not in ("greedy", "random")]
    if unknown or not names or not bots or args.games < 1:
        parser.error(f"bad --decks/--bots/--games: {', '.join(unknown) or 'empty'}")
    pool = {name: library[name] for name in names}
    out = sys.stdout
    for i in range(args.games):
        for row in play_match(i, args.seed_from + i, pool, bots, args.coin):
            out.write(json.dumps(row) + "\n")
    return 0


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        if isinstance(stream, io.TextIOWrapper):
            stream.reconfigure(errors="backslashreplace")
    try:
        sys.exit(main())
    except SystemExit as exit_:
        if isinstance(exit_.code, str):
            print(exit_.code, file=sys.stderr)
            sys.exit(2)
        raise
