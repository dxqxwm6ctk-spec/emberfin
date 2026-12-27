"""The sounds of eating, made from two recordings on freesound.org, both CC0 (public domain):
water_gulp_56271 "Water_Gulp.wav" by Q.K.   https://freesound.org/people/Q.K./sounds/56271/    -> eat_0..2, ordinary fish
carrotnom_106392 "carrotnom.wav" by j1987   https://freesound.org/people/j1987/sounds/106392/  -> eat_big, big fish and rivals
Run from the project folder; needs ffmpeg."""
import subprocess, wave, numpy as np
R = 44100
def load(n): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'Art/src/eat/{n}.mp3', '-ac', '1', '-ar', str(R), '-f', 's16le', '-'], stdout=subprocess.PIPE, check=True).stdout, '<i2') / 32768
def save(n, x, start, length, pitch=1.0, drive=1.0):
    x = x[int(start * R):int((start + length) * R)]; x = np.interp(np.arange(0, len(x) - 1, pitch), np.arange(len(x)), x); x = np.tanh(x / np.abs(x).max() * drive); a, b = 60, 700; x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.linspace(1, 0, b); x *= .89 / np.abs(x).max()
    with wave.open(f'Assets/Lumivore/Audio/{n}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype('<i2').tobytes())
    print(n, f'{len(x) / R * 1000:.0f} ms, loudest 50 ms {max(np.sqrt(np.mean(x[i:i + 2205] ** 2)) for i in range(0, len(x), 1100)):.2f}')
g = load('water_gulp_56271'); [save(f'eat_{i}', g, .012, .152, p, 1.6) for i, p in enumerate((1, 1.08, .93))]
save('eat_big', load('carrotnom_106392'), .026, .34, 1, 4)
