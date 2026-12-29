"""The four fighters. One shared, smooth, plain body; only colours and the head differ."""
from kit import Part, turn

#            top       legs        shoes    skin
OUTFITS = {
    "blue":   ("blue", "blue", "white", "skin"),
    "red":    ("red", "red", "white", "skin"),
    "rapper": ("tee", "jeans", "white", "brown"),
    "alien":  ("suit", "suit", "suitDark", "alien"),
}


def limb(top, end, colour, cut=None, below=None):
    """A soft tube with round ends, so that elbows and knees never show a gap."""
    c = lambda y: below if cut is not None and y < cut else colour
    rings = [(-.2 - end * .85, end * .4), (-.2 - end * .45, end * .85), (-.2, end)]
    if cut is not None:
        rings += [(cut, (top + end) / 2 * 1.0, colour), (cut + .001, (top + end) / 2 * 1.14)]
    rings += [(.2, top), (.2 + top * .45, top * .85), (.2 + top * .85, top * .4)]
    return Part().lathe([(y, r, c(y) if len(x) == 0 else x[0]) for y, r, *x in rings], colour, sides=10)


def body(top):
    p = Part()
    # One bean from hips to neck. The missing arm is a small round stump.
    p.lathe([(-.3, .15), (-.2, .185), (0, .205), (.14, .222), (.23, .2), (.31, .13), (.36, .05)], top, sides=14, flat=.74)
    p.blob((-.215, .165, 0), (.095, .085, .085), top, n=3, power=2.1)
    return p


def shorts(legs):
    return Part().lathe([(-.15, .08), (-.1, .16), (0, .195), (.1, .19), (.16, .12)], legs, sides=14, flat=.78)


def boot(shoe):
    return Part().blob((0, -.035, .062), (.098, .083, .185), shoe, n=3, power=2.4, shape=lambda x, y, z: (x, max(y, -.8), z))


def glove():
    p = Part()
    p.blob((.01, 0, .02), (.21, .185, .225), "team", n=4, power=2.2)
    p.blob((-.185, .03, .02), (.07, .072, .115), "team", n=3, power=2.1)
    p.lathe([(-.27, .1), (-.27, .118), (-.12, .13)], "white", sides=12, rot=(90, 0, 0))
    return p


def skull(skin, wide=0.):
    """An egg. `wide` swells the top, for the alien."""
    return Part().blob((0, 0, 0), (.29, .335, .29), skin, n=5, power=2.15,
                       shape=lambda x, y, z: (x * (1 - .06 * y + wide * max(-.4, y)), y, z * (1 + wide * .5 * max(0, y))))


def hair_cap(p, colour):
    """Half an egg, tipped back so that it ends above the brows and low on the neck."""
    p.blob((0, .006, -.004), (.318, .362, .318), colour, n=5, power=2, shape=lambda x, y, z: turn((x, y, z), -24), skip=lambda x, y, z: y < .1)


# Loose parts swing around this point of the head.
PIVOT = (0, .2, 0)


def dangle(who):
    """Antennae or braids: the part that wobbles in the game."""
    p = Part()
    if who == "alien":
        for s in (-1, 1):
            p.lathe([(0, .02), (.15, .014)], "alien", sides=6, at=(s * .12, .3 - PIVOT[1], 0), rot=(0, 0, s * -20))
            p.blob((s * .175, .455 - PIVOT[1], 0), (.042, .042, .042), "alien", n=2, power=2)
    if who == "rapper":
        for x, z, lean in ((-.29, .1, -10), (-.31, -.05, -12), (-.22, -.22, -8), (0, -.3, 0), (.22, -.22, 8), (.31, -.05, 12), (.29, .1, 10)):
            p.lathe([(-.17, .012), (-.15, .034), (.1, .042), (.15, .02)], "braid", sides=6, at=(x, .05 - PIVOT[1], z), rot=(-z * 40, 0, lean))
    return p


def head(who):
    if who == "alien":
        return skull("alien", .2)
    if who == "rapper":
        p = skull("brown")
        hair_cap(p, "braid")
        return p
    p = skull("skin"); hair_cap(p, "hair")
    return p


def face(who, look):
    """Four faces: calm, hurt, out and blink."""
    p, alien = Part(), who == "alien"
    x0, y0, z0 = (.115, .02, .262) if not alien else (.125, .035, .275)
    for s in (-1, 1):
        if look == "blink":
            p.box((s * x0, y0 - .01, z0 + .008), (.06, .011, .016), "ink", rot=(0, s * 14, 0))
        elif alien and look != "hurt":
            p.blob((s * x0, y0, z0 - .035), (.1, .13, .055), "ink", n=4, power=2.1, rot=(0, s * 20, s * -24))
        elif look != "hurt":
            p.blob((s * x0, y0, z0 - .02), (.09, .095, .062), "white", n=4, power=2.1)
        if look == "calm" and not alien:
            p.blob((s * (x0 - .018), y0 - .004, z0 + .037), (.027, .03, .01), "ink", n=2, power=2)
        if look == "hurt":
            for d in (-1, 1):
                p.box((s * x0, y0 + d * .026, z0 + .008), (.055, .013, .016), "ink", rot=(0, s * 14, s * d * 28))
        if look == "out":
            for r in (-45, 45):
                p.box((s * x0, y0, z0 + (.026 if alien else .042)), (.05, .011, .01), "white" if alien else "ink", rot=(0, s * 14, r))
        if not alien:
            p.box((s * (x0 + .005), y0 + (.12 if look in ("calm", "blink") else .135), z0 + .012), (.062, .014, .02),
                  "braid" if who == "rapper" else "hair", rot=(0, s * 14, s * (8 if look in ("calm", "blink") else -14)))
    if look == "hurt":
        p.blob((0, -.17, .238), (.05, .045, .03), "ink", n=3, power=2.1)
    else:
        p.box((0, -.165, .256), (.045, .009, .016), "ink")
    return p


def parts(who):
    top, legs, shoe, skin = OUTFITS[who]
    sleeve = who == "rapper"
    torso = body(top)
    if who == "rapper":   # one plain chain
        torso.band(.225, .25, lambda y: (.19, .14), "gold", sides=14, power=2, out=.02)
    arm = limb(.088, .07, top, .02, skin) if sleeve else limb(.088, .072, top)
    fore = limb(.07, .066, skin if sleeve else top)
    leg, calf = limb(.105, .088, legs), limb(.086, .074, legs)
    return {"Head": head(who), "FaceCalm": face(who, "calm"), "FaceHurt": face(who, "hurt"), "FaceOut": face(who, "out"),
            "FaceBlink": face(who, "blink"), **({"Dangle": dangle(who)} if who in ("rapper", "alien") else {}),
            "Body": torso, "Shorts": shorts(legs), "ThighL": leg, "ThighR": leg, "ShinL": calf, "ShinR": calf,
            "BootL": boot(shoe), "BootR": boot(shoe), "Upper": arm, "Forearm": fore, "Glove": glove()}
