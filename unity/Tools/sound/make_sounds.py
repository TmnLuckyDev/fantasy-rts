#!/usr/bin/env python3
"""AI-054: every sound of the game, synthesised from arithmetic only (standard library; no samples, no downloads).

    python unity/Tools/sound/make_sounds.py [--preview <dir>]

Writes unity/Assets/AshAndIron/Resources/AshAndIron/Sound/<cue>_<n>.bytes: a WAV file (mono, 16 bit, 24 kHz) under
a name Unity keeps as raw data, because the Web build's AAC import put clicks into the short ones and muted the sharp ones
(AI-426). The game builds the clips from these samples. The output is deterministic (seeded noise). --preview also writes all-sounds.wav (every file in sequence), all-sounds.txt (start
times) and, with Pillow installed, sheet.png (waveform and spectrogram of each file). Levels and click checks are
printed for every file and the script fails when one is out of bounds.
"""
import argparse, cmath, math, os, random, struct, sys, wave

SR = 24000
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "AshAndIron", "Resources", "AshAndIron", "Sound")


# ---- building blocks ----
def silence(sec):
    return [0.0] * int(SR * sec)


def decay(t, tau, attack=0.002):
    return min(1.0, t / attack) * math.exp(-t / tau)


def release(x, sec=0.008):
    """Every generator ends at zero: a note cut off while still ringing would click inside a mix."""
    n = min(len(x), int(SR * sec))
    for i in range(n):
        x[-1 - i] *= i / n
    return x


def tone(sec, freq, tau, shape="sine", attack=0.002, glide=None, vib=0.0, vib_hz=6.0):
    """One decaying oscillator; glide = end frequency (exponential), vib = relative vibrato depth."""
    out, phase = [], 0.0
    n = int(SR * sec)
    for i in range(n):
        t = i / SR
        f = freq if glide is None else freq * (glide / freq) ** (i / n)
        f *= 1 + vib * math.sin(2 * math.pi * vib_hz * t)
        phase += f / SR
        x = phase % 1.0
        if shape == "sine":
            v = math.sin(2 * math.pi * x)
        elif shape == "triangle":
            v = 4 * abs(x - 0.5) - 1
        else:  # "reed": a soft saw, six harmonics
            v = sum(math.sin(2 * math.pi * k * x) / k for k in range(1, 7)) * 0.6
        out.append(v * decay(t, tau, attack))
    return release(out)


def noise(sec, tau, rng, attack=0.001):
    return release([rng.uniform(-1, 1) * decay(i / SR, tau, attack) for i in range(int(SR * sec))])


def lowpass(x, hz):
    a, y, out = 1 - math.exp(-2 * math.pi * hz / SR), 0.0, []
    for v in x:
        y += a * (v - y)
        out.append(y)
    return out


def highpass(x, hz):
    low = lowpass(x, hz)
    return [a - b for a, b in zip(x, low)]


def mix(*parts):
    """parts = (start seconds, gain, samples)"""
    n = max(int(s * SR) + len(x) for s, _, x in parts)
    out = [0.0] * n
    for s, g, x in parts:
        o = int(s * SR)
        for i, v in enumerate(x):
            out[o + i] += g * v
    return out


def partials(sec, base, table, tau):
    """Inharmonic metal: table = (ratio, gain, tau scale)."""
    return mix(*[(0, g, tone(sec, base * r, tau * k)) for r, g, k in table])


def finish(x, peak_db, fade_out=0.012):
    mean = sum(x) / len(x)
    x = [v - mean for v in x]
    x = highpass(x, 35)
    fi, fo = int(SR * 0.002), int(SR * fade_out)
    for i in range(min(fi, len(x))):
        x[i] *= i / fi
    for i in range(min(fo, len(x))):
        x[-1 - i] *= i / fo
    top = max(abs(v) for v in x) or 1.0
    k = 10 ** (peak_db / 20) / top
    return [v * k for v in x]


# ---- the cues ----
def ui_tap(r, i):
    return finish(mix((0, 1, tone(0.045, 1100 - 180 * i, 0.012, "triangle", glide=760 - 120 * i))), -14)


def order_ok(r, i):
    a, b = [(587.33, 880.0), (659.25, 987.77)][i]
    return finish(mix((0, 0.8, tone(0.09, a, 0.04, "triangle")), (0.06, 1, tone(0.12, b, 0.045, "triangle"))), -13)


def order_no(r, i):
    buzz = lambda f: lowpass(tone(0.09, f, 0.09, "reed", attack=0.006), 900)
    return finish(mix((0, 1, buzz(196)), (0.11, 1, buzz(146.83))), -11)


def select_human(r, i):
    return finish(mix((0, 1, tone(0.22, 523.25, 0.08)), (0.015, 0.7, tone(0.2, 783.99, 0.07)), (0.015, 0.18, tone(0.14, 1568, 0.04))), -13)


def select_orc(r, i):
    body = lowpass(tone(0.22, 138.6, 0.08, "reed", attack=0.008, glide=116.5), 700)
    return finish(mix((0, 1, body), (0, 0.5, tone(0.2, 69.3, 0.07)), (0, 0.5, lowpass(noise(0.05, 0.012, r), 600))), -11)


def select_dwarf(r, i):
    anvil = partials(0.24, 610, [(1, 1, 1), (2.76, 0.6, 0.6), (5.4, 0.3, 0.35)], 0.075)
    return finish(mix((0, 1, anvil), (0, 0.25, highpass(noise(0.02, 0.004, r), 2500))), -13)


def select_elf(r, i):
    return finish(mix((0, 1, tone(0.3, 1046.5, 0.11, vib=0.008)), (0.04, 0.6, tone(0.28, 1567.98, 0.1, vib=0.008)),
                      (0.08, 0.35, tone(0.24, 2093, 0.08)), (0, 0.06, highpass(noise(0.2, 0.06, r, 0.03), 4000))), -15)


def select_undead(r, i):
    a = tone(0.32, 220, 0.14, "triangle", attack=0.05, vib=0.015, vib_hz=9)
    b = tone(0.32, 233.08, 0.14, attack=0.06)
    breath = lowpass(highpass(noise(0.3, 0.1, r, 0.08), 500), 1600)
    return finish(mix((0, 0.8, a), (0, 0.7, b), (0, 0.5, breath)), -13)


def place(r, i):
    return finish(mix((0, 1, tone(0.18, 130, 0.05, glide=80)), (0, 0.9, lowpass(noise(0.1, 0.025, r), 900)),
                      (0.07, 0.45, lowpass(noise(0.08, 0.018, r), 1400))), -9)


def hammer(r, i):
    f = [820, 930, 740][i]
    knock = partials(0.09, f, [(1, 1, 1), (2.32, 0.5, 0.6), (4.1, 0.25, 0.4)], 0.018)
    return finish(mix((0, 0.8, knock), (0, 0.7, lowpass(highpass(noise(0.03, 0.006, r), 700), 3500)),
                      (0, 0.6, tone(0.08, 170 + 15 * i, 0.02, glide=110))), -12)


def built(r, i):
    note = lambda f, d: mix((0, 1, tone(d, f, d * 0.35, "triangle", attack=0.006)), (0, 0.25, tone(d, f * 2, d * 0.2)))
    return finish(mix((0, 0.8, note(392.0, 0.18)), (0.11, 0.85, note(493.88, 0.18)), (0.22, 1, note(587.33, 0.4))), -10)


def trained(r, i):
    horn = lambda f, d: lowpass(tone(d, f, d * 0.8, "reed", attack=0.02), 1500)
    return finish(mix((0, 0.9, horn(293.66, 0.13)), (0.12, 1, horn(440.0, 0.26))), -11)


def sword(r, i):
    base = [1450, 1720, 1280][i]
    ring = partials(0.16, base, [(1, 0.6, 1), (1.47, 0.5, 0.8), (2.09, 0.4, 0.6), (3.14, 0.3, 0.45), (4.21, 0.2, 0.3)], 0.04)
    clash = highpass(noise(0.05, 0.01, r), 2000)
    return finish(mix((0, 0.8, clash), (0, 0.9, ring), (0, 0.35, tone(0.06, 210, 0.015, glide=130))), -10)


def arrow_shot(r, i):
    twang = tone(0.14, [330, 370][i], 0.035, "triangle", glide=[240, 270][i], vib=0.04, vib_hz=38)
    air = lowpass(highpass(noise(0.16, 0.05, r, 0.04), 1200), 4500)
    return finish(mix((0, 1, twang), (0.015, 0.55, air)), -13)


def arrow_hit(r, i):
    thock = lowpass(noise(0.07, 0.01, r), [1500, 1900][i])
    return finish(mix((0, 1, thock), (0, 0.8, tone(0.08, [190, 220][i], 0.018, glide=110))), -12)


def siege(r, i):
    boom = tone(0.5, [105, 92][i], 0.12, glide=44)
    grit = lowpass(noise(0.4, 0.09, r), 420)
    crack = lowpass(noise(0.05, 0.01, r), 2600)
    return finish(mix((0, 1, boom), (0, 1.4, grit), (0, 0.5, crack)), -8)


def death(r, i):
    fall = tone(0.2, [240, 205, 275][i], 0.07, "triangle", glide=[90, 75, 100][i])
    thud = mix((0, 1, lowpass(noise(0.12, 0.03, r), 500)), (0, 0.9, tone(0.12, 85, 0.035, glide=55)))
    return finish(mix((0, 0.45, fall), (0.11 + 0.015 * i, 1, thud)), -11)


def collapse(r, i):
    rumble = lowpass(noise(1.0, 0.33, r, 0.05), 320)
    parts = [(0, 3.0, rumble), (0, 0.6, tone(0.7, [78, 66][i], 0.22, glide=38))]
    for k in range(14):
        at = 0.02 + 0.62 * r.random() ** 1.4
        parts.append((at, 0.9 * (1 - at), lowpass(noise(0.07, 0.012, r), r.uniform(900, 2600))))
    return finish(mix(*parts), -8, fade_out=0.12)


def alarm(r, i):
    horn = lambda f: lowpass(tone(0.2, f, 0.5, "reed", attack=0.025), 1800)
    parts = []
    for k in range(2):
        parts += [(k * 0.42, 1, horn(440.0)), (k * 0.42 + 0.2, 1, horn(349.23))]
    return finish(mix(*parts), -8, fade_out=0.05)


def brass(f, d, tau):
    return mix((0, 1, lowpass(tone(d, f, tau, "reed", attack=0.025), 2000)), (0, 0.3, tone(d, f / 2, tau, "triangle", attack=0.03)))


def victory(r, i):
    line = [(0.0, 392.0, 0.22), (0.22, 523.25, 0.22), (0.44, 659.25, 0.22), (0.66, 783.99, 0.3), (0.98, 659.25, 0.16), (1.14, 783.99, 0.95)]
    parts = [(at, 1, brass(f, d, d * 1.1)) for at, f, d in line]
    parts += [(1.14, 0.55, brass(523.25, 0.95, 0.9)), (1.14, 0.45, brass(392.0, 0.95, 0.9))]
    return finish(mix(*parts), -8, fade_out=0.18)


def defeat(r, i):
    line = [(0.0, 392.0, 0.42), (0.42, 349.23, 0.42), (0.84, 311.13, 0.42), (1.26, 261.63, 1.1)]
    parts = [(at, 1, brass(f, d, d * 0.9)) for at, f, d in line]
    parts += [(1.26, 0.5, brass(155.56, 1.1, 0.8)), (1.26, 0.6, lowpass(noise(0.9, 0.3, r, 0.02), 200))]
    return finish(mix(*parts), -9, fade_out=0.25)


def gold(r, i):
    return finish(mix((0, 1, tone(0.09, 1975.5, 0.025)), (0.025, 0.7, tone(0.09, 2637, 0.025))), -24)


# name, variants, maker. FirstMatchSoundRules.Variants must match (the fixture checks it).
CUES = [("ui_tap", 2, ui_tap), ("order_ok", 2, order_ok), ("order_no", 1, order_no),
        ("select_human", 1, select_human), ("select_orc", 1, select_orc), ("select_dwarf", 1, select_dwarf),
        ("select_elf", 1, select_elf), ("select_undead", 1, select_undead), ("place", 1, place), ("hammer", 3, hammer),
        ("built", 1, built), ("trained", 1, trained), ("sword", 3, sword), ("arrow_shot", 2, arrow_shot),
        ("arrow_hit", 2, arrow_hit), ("siege", 2, siege), ("death", 3, death), ("collapse", 2, collapse),
        ("alarm", 1, alarm), ("victory", 1, victory), ("defeat", 1, defeat), ("gold", 1, gold)]


def write(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(round(v * 32767))) for v in x))


def db(v):
    return 20 * math.log10(v) if v > 0 else -999.0


def measure(x):
    peak = max(abs(v) for v in x)
    rms = math.sqrt(sum(v * v for v in x) / len(x))
    jump = max(abs(x[i] - x[i - 1]) for i in range(1, len(x)))
    return dict(sec=len(x) / SR, peak=db(peak), rms=db(rms), first=abs(x[0]), last=abs(x[-1]),
                jump=jump / peak, clipped=sum(1 for v in x if abs(v) >= 0.999), dc=abs(sum(x) / len(x)))


def fft(x):
    n = len(x)
    if n == 1:
        return x
    e, o = fft(x[0::2]), fft(x[1::2])
    t = [cmath.exp(-2j * math.pi * k / n) * o[k] for k in range(n // 2)]
    return [e[k] + t[k] for k in range(n // 2)] + [e[k] - t[k] for k in range(n // 2)]


def sheet(path, sounds):
    from PIL import Image, ImageDraw
    row, wide, label = 72, 620, 150
    img = Image.new("RGB", (label + 2 * wide + 10, row * len(sounds)), (16, 18, 20))
    d = ImageDraw.Draw(img)
    longest = max(len(x) for _, x in sounds)
    hann = [0.5 - 0.5 * math.cos(2 * math.pi * i / 255) for i in range(256)]
    for k, (name, x) in enumerate(sounds):
        top, mid = k * row, k * row + row // 2
        m = measure(x)
        d.text((6, top + 10), name, fill=(235, 235, 220))
        d.text((6, top + 30), "%.2f s  peak %.1f dB" % (m["sec"], m["peak"]), fill=(150, 160, 160))
        d.text((6, top + 44), "rms %.1f dB" % m["rms"], fill=(150, 160, 160))
        # waveform: common time scale, full-scale height
        used = max(1, wide * len(x) // longest)
        for c in range(used):
            part = x[c * len(x) // used:max(c * len(x) // used + 1, (c + 1) * len(x) // used)]
            d.line([(label + c, mid - max(part) * (row // 2 - 2)), (label + c, mid - min(part) * (row // 2 - 2))], fill=(120, 200, 255))
        # spectrogram 0..12 kHz, same time scale
        for c in range(0, used, 2):
            at = c * len(x) // used
            frame = [(x[at + i] if at + i < len(x) else 0) * hann[i] for i in range(256)]
            spec = fft(frame)
            for b in range(0, 128, 2):
                level = max(0.0, min(1.0, (db(abs(spec[b]) / 64) + 70) / 60))
                y = top + row - 4 - b // 2
                d.rectangle([label + wide + 10 + c, y, label + wide + 11 + c, y], fill=(int(255 * level), int(200 * level * level), int(60 + 80 * level) if level else 25))
        d.line([(0, top), (img.width, top)], fill=(50, 54, 58))
    img.save(path)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview", help="directory for all-sounds.wav, all-sounds.txt and sheet.png")
    args = ap.parse_args()
    os.makedirs(OUT, exist_ok=True)
    sounds, total, bad = [], 0, []
    print("%-16s %6s %7s %7s %6s %6s %5s" % ("file", "sec", "peak", "rms", "jump", "edges", "clip"))
    for name, count, make in CUES:
        for i in range(count):
            key = "%s_%d" % (name, i + 1)
            x = make(random.Random(key), i)
            x = [round(v * 32767) / 32767 for v in x]
            path = os.path.join(OUT, key + ".bytes")
            write(path, x)
            total += os.path.getsize(path)
            m = measure(x)
            print("%-16s %6.2f %7.1f %7.1f %6.2f %6.0f %5d" % (key, m["sec"], m["peak"], m["rms"], m["jump"], max(m["first"], m["last"]) * 32767, m["clipped"]))
            # no clipping, silent first and last sample, no step bigger than the peak itself, no offset
            if m["clipped"] or m["peak"] > -6 or max(m["first"], m["last"]) > 1 / 32767 or m["jump"] > 1.2 or m["dc"] > 0.01:
                bad.append(key)
            sounds.append((key, x))
    print("files=%d source_bytes=%d seconds=%.2f" % (len(sounds), total, sum(len(x) for _, x in sounds) / SR))
    if args.preview:
        os.makedirs(args.preview, exist_ok=True)
        joined, times = [], []
        for key, x in sounds:
            joined += silence(0.5)
            times.append("%6.2f s  %s" % (len(joined) / SR, key))
            joined += x
        joined += silence(0.5)
        write(os.path.join(args.preview, "all-sounds.wav"), joined)
        with open(os.path.join(args.preview, "all-sounds.txt"), "w") as f:
            f.write("\n".join(times) + "\n")
        try:
            sheet(os.path.join(args.preview, "sheet.png"), sounds)
        except ImportError:
            print("Pillow not installed: no sheet.png")
    if bad:
        sys.exit("FAILED level or click check: " + ", ".join(bad))
    print("CHECK_OK")


if __name__ == "__main__":
    main()
