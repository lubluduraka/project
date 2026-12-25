#!/usr/bin/env python3
"""Prepare raw audio files for Unity (44.1 kHz, 16-bit PCM WAV).

Features:
- Uses ffmpeg when available (supports .wav, .mp3, .ogg, .flac, .m4a, etc.).
- Falls back cleanly to Python stdlib for .wav inputs if ffmpeg is missing.
- Automatically chooses Mono vs Stereo based on filename prefix.
- Trims leading/trailing silence, adds micro fade-in/out to prevent clicks,
  normalizes peak level (-3 dBFS for SFX/footsteps, -14 dBFS for ambience/music),
  and optionally applies a seamless crossfade loop.
"""

from __future__ import annotations

import argparse
import math
import shutil
import struct
import subprocess
import sys
import tempfile
import wave
from pathlib import Path
from typing import List, Tuple

TARGET_SR = 44100
SUPPORTED_EXTS = {".wav", ".mp3", ".ogg", ".flac", ".m4a", ".aif", ".aiff"}

MONO_PREFIXES = (
    "step",
    "drawer",
    "pickup",
    "radioclick",
    "clocktick",
    "floorthud",
    "wood",
    "coat",
    "crow",
    "swing",
)

AMBIENCE_PREFIXES = (
    "weather",
    "birds",
    "stream",
    "bridgewater",
    "campfire",
    "roomtone",
    "hydrohum",
    "echo",
    "motif",
    "static",
    "clocktick",
    "swing",
)

STEREO_PREFIXES = (
    "weather",
    "birds",
    "stream",
    "bridgewater",
    "campfire",
    "roomtone",
    "hydrohum",
    "echo",
    "motif",
    "titlechord",
)


def classify_file(stem: str) -> Tuple[int, float, bool]:
    """Return (target_channels, target_peak_db, is_ambience_or_loop)."""
    low = stem.lower()
    if low.startswith(MONO_PREFIXES):
        channels = 1
    elif low.startswith(STEREO_PREFIXES):
        channels = 2
    else:
        channels = 1

    is_ambience = low.startswith(AMBIENCE_PREFIXES)
    target_db = -14.0 if is_ambience else -3.0
    return channels, target_db, is_ambience


def read_wav_pcm16(path: Path) -> Tuple[List[List[float]], int]:
    """Read a PCM WAV file into per-channel float lists in [-1, 1]."""
    with wave.open(str(path), "rb") as wf:
        n_channels = wf.getnchannels()
        sampwidth = wf.getsampwidth()
        framerate = wf.getframerate()
        n_frames = wf.getnframes()
        raw = wf.readframes(n_frames)

    if sampwidth == 2:
        fmt = f"<{n_frames * n_channels}h"
        vals = struct.unpack(fmt, raw)
        scale = 32768.0
    elif sampwidth == 1:
        vals = tuple(b - 128 for b in raw)
        scale = 128.0
    elif sampwidth == 4:
        fmt = f"<{n_frames * n_channels}i"
        vals = struct.unpack(fmt, raw)
        scale = 2147483648.0
    elif sampwidth == 3:
        out = []
        for i in range(0, len(raw), 3):
            b0, b1, b2 = raw[i], raw[i + 1], raw[i + 2]
            v = b0 | (b1 << 8) | (b2 << 16)
            if v & 0x800000:
                v -= 0x1000000
            out.append(v)
        vals = tuple(out)
        scale = 8388608.0
    else:
        raise ValueError(f"Unsupported sample width ({sampwidth} bytes) in {path}")

    channels: List[List[float]] = [[] for _ in range(n_channels)]
    for i in range(0, len(vals), n_channels):
        for ch in range(n_channels):
            channels[ch].append(vals[i + ch] / scale)
    return channels, framerate


def write_wav_pcm16(path: Path, channels: List[List[float]], sr: int) -> None:
    n_channels = len(channels)
    n_frames = len(channels[0]) if channels else 0
    path.parent.mkdir(parents=True, exist_ok=True)
    interleaved = []
    for i in range(n_frames):
        for ch in range(n_channels):
            s = max(-1.0, min(1.0, channels[ch][i]))
            interleaved.append(int(round(s * 32767.0)))
    raw = struct.pack(f"<{len(interleaved)}h", *interleaved)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(n_channels)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(raw)


def resample_linear(samples: List[float], src_sr: int, dst_sr: int) -> List[float]:
    if src_sr == dst_sr or not samples:
        return samples
    ratio = src_sr / dst_sr
    out_len = max(1, int(round(len(samples) / ratio)))
    last = len(samples) - 1
    out = []
    for i in range(out_len):
        pos = i * ratio
        idx = int(pos)
        frac = pos - idx
        if idx >= last:
            out.append(samples[last])
        else:
            out.append(samples[idx] * (1.0 - frac) + samples[idx + 1] * frac)
    return out


def convert_channels(channels: List[List[float]], target_channels: int) -> List[List[float]]:
    if len(channels) == target_channels:
        return channels
    if target_channels == 1:
        n = len(channels[0])
        m = len(channels)
        return [[sum(channels[ch][i] for ch in range(m)) / m for i in range(n)]]
    if len(channels) == 1 and target_channels == 2:
        return [list(channels[0]), list(channels[0])]
    return channels[:target_channels]


def trim_silence(channels: List[List[float]], threshold_db: float = -48.0, pad_ms: float = 12.0, sr: int = TARGET_SR) -> List[List[float]]:
    if not channels or not channels[0]:
        return channels
    thresh = 10.0 ** (threshold_db / 20.0)
    n = len(channels[0])
    start = 0
    while start < n and max(abs(ch[start]) for ch in channels) < thresh:
        start += 1
    end = n - 1
    while end > start and max(abs(ch[end]) for ch in channels) < thresh:
        end -= 1
    pad = int(sr * pad_ms / 1000.0)
    start = max(0, start - pad)
    end = min(n, end + pad + 1)
    if end <= start:
        return channels
    return [ch[start:end] for ch in channels]


def apply_fades(channels: List[List[float]], fade_in_ms: float = 8.0, fade_out_ms: float = 15.0, sr: int = TARGET_SR) -> None:
    if not channels or not channels[0]:
        return
    n = len(channels[0])
    fi = min(int(sr * fade_in_ms / 1000.0), n // 2)
    fo = min(int(sr * fade_out_ms / 1000.0), n // 2)
    for ch in channels:
        for i in range(fi):
            ch[i] *= i / max(1, fi)
        for i in range(fo):
            ch[n - 1 - i] *= i / max(1, fo)


def apply_crossfade_loop(channels: List[List[float]], crossfade_sec: float, sr: int = TARGET_SR) -> List[List[float]]:
    if not channels or not channels[0]:
        return channels
    n = len(channels[0])
    xf = int(sr * crossfade_sec)
    if xf <= 0 or n <= xf * 2:
        return channels
    out = []
    for ch in channels:
        head = ch[:xf]
        body = ch[xf : n - xf]
        tail = ch[n - xf :]
        blended = []
        for i in range(xf):
            t = i / max(1, xf - 1)
            # Equal-power crossfade
            g_out = math.cos(t * math.pi * 0.5)
            g_in = math.sin(t * math.pi * 0.5)
            blended.append(tail[i] * g_out + head[i] * g_in)
        out.append(body + blended)
    return out


def normalize_peak(channels: List[List[float]], target_db: float) -> None:
    peak = 0.0
    for ch in channels:
        for s in ch:
            a = abs(s)
            if a > peak:
                peak = a
    if peak < 1e-6:
        return
    gain = (10.0 ** (target_db / 20.0)) / peak
    for ch in channels:
        for i in range(len(ch)):
            ch[i] = max(-1.0, min(1.0, ch[i] * gain))


def decode_with_ffmpeg(src: Path, dst_wav: Path, ffmpeg_path: str, channels: int) -> None:
    cmd = [
        ffmpeg_path,
        "-y",
        "-hide_banner",
        "-loglevel",
        "error",
        "-i",
        str(src),
        "-ar",
        str(TARGET_SR),
        "-ac",
        str(channels),
        "-c:a",
        "pcm_s16le",
        str(dst_wav),
    ]
    subprocess.run(cmd, check=True)


def process_file(
    src: Path,
    dst: Path,
    ffmpeg_path: str | None,
    enable_loop: bool,
    crossfade_sec: float,
    trim_threshold_db: float,
) -> str:
    target_ch, target_db, is_ambience = classify_file(src.stem)

    if ffmpeg_path:
        with tempfile.TemporaryDirectory() as td:
            tmp_wav = Path(td) / "decoded.wav"
            decode_with_ffmpeg(src, tmp_wav, ffmpeg_path, target_ch)
            channels, sr = read_wav_pcm16(tmp_wav)
    else:
        if src.suffix.lower() != ".wav":
            return f"SKIP (no ffmpeg for {src.suffix}): {src.name}"
        channels, sr = read_wav_pcm16(src)
        channels = convert_channels(channels, target_ch)
        if sr != TARGET_SR:
            channels = [resample_linear(ch, sr, TARGET_SR) for ch in channels]
            sr = TARGET_SR

    if not (enable_loop and is_ambience):
        channels = trim_silence(channels, threshold_db=trim_threshold_db, sr=sr)

    if enable_loop and is_ambience:
        channels = apply_crossfade_loop(channels, crossfade_sec, sr=sr)
    else:
        apply_fades(channels, fade_in_ms=6.0, fade_out_ms=14.0, sr=sr)

    normalize_peak(channels, target_db)
    write_wav_pcm16(dst, channels, sr)
    dur = len(channels[0]) / float(sr) if channels and channels[0] else 0.0
    mode = "loop" if (enable_loop and is_ambience) else "oneshot"
    return f"OK   {src.name} -> {dst.name} ({target_ch}ch, {sr}Hz, {dur:.2f}s, {target_db:.0f}dB, {mode})"


def parse_args() -> argparse.Namespace:
    p = argparse.ArgumentParser(
        description="Batch-convert raw audio into Unity-ready 44.1 kHz 16-bit PCM WAV files."
    )
    p.add_argument("input_dir", type=Path, help="Folder containing raw audio files (e.g. raw_audio/)")
    p.add_argument("output_dir", type=Path, help="Destination folder for prepared WAVs (e.g. prepared_audio/)")
    p.add_argument(
        "--loop",
        action="store_true",
        help="Create seamless equal-power crossfade loops for ambience/drone/music files.",
    )
    p.add_argument(
        "--crossfade",
        type=float,
        default=1.5,
        help="Crossfade length in seconds when --loop is enabled (default: 1.5).",
    )
    p.add_argument(
        "--trim-db",
        type=float,
        default=-48.0,
        help="Silence trim threshold in dBFS for one-shots (default: -48.0).",
    )
    return p.parse_args()


def main() -> int:
    args = parse_args()
    if not args.input_dir.exists() or not args.input_dir.is_dir():
        print(f"Error: input_dir does not exist or is not a directory: {args.input_dir}", file=sys.stderr)
        return 1

    ffmpeg_path = shutil.which("ffmpeg")
    if ffmpeg_path:
        print(f"Using ffmpeg: {ffmpeg_path}")
    else:
        print("ffmpeg not found on PATH — using Python stdlib fallback (.wav inputs only).")

    files = sorted(
        f for f in args.input_dir.iterdir() if f.is_file() and f.suffix.lower() in SUPPORTED_EXTS
    )
    if not files:
        print(f"No supported audio files found in {args.input_dir}")
        return 0

    args.output_dir.mkdir(parents=True, exist_ok=True)
    ok_count = 0
    for src in files:
        dst = args.output_dir / f"{src.stem}.wav"
        try:
            msg = process_file(src, dst, ffmpeg_path, args.loop, args.crossfade, args.trim_db)
            print(msg)
            if msg.startswith("OK"):
                ok_count += 1
        except Exception as exc:
            print(f"FAIL {src.name}: {exc}", file=sys.stderr)

    print(f"Done: {ok_count}/{len(files)} files prepared in {args.output_dir}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
