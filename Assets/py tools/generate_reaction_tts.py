"""
Generate 12 short lane-object reaction TTS clips into Assets/Audio/Reactions/.

Run from repo root:
    python "Assets/py tools/generate_reaction_tts.py"
"""

import asyncio
from pathlib import Path
import edge_tts

VOICE = "en-IN-NeerjaExpressiveNeural"
RATE = "+6%"   # crisp, brisk delivery for short in-game reactions
PITCH = "+2Hz"

REPO_ROOT = Path(__file__).resolve().parents[2]
OUTPUT_DIR = REPO_ROOT / "Assets" / "Audio" / "Reactions"

REACTION_CLIPS = {
    "rx_water_cluster.mp3": "Small streams make the river stronger.",
    "rx_trickle_drop.mp3": "Every saved drop keeps it flowing.",
    "rx_bank_inlet.mp3": "Bank trees hold the soil and keep the river flowing.",
    "rx_log_debris.mp3": "Clear wood debris slows the river.",
    "rx_boulder.mp3": "Watch out for heavy boulders.",
    "rx_silt_bar.mp3": "Too much silt dries the channel.",
    "rx_eroded_bank.mp3": "Bare banks collapse into mud.",
    "rx_farm_runoff.mp3": "Excess fertilizers pollute the stream.",
    "rx_sewage_drain.mp3": "Untreated sewage poisons the river.",
    "rx_municipal_waste.mp3": "Dumped waste blocks the Musi.",
    "rx_industrial_toxic.mp3": "Toxic waste must stay out of water.",
    "rx_land_encroachment.mp3": "Encroachment squeezes the river dry.",
}


async def generate_clip(filename: str, text: str) -> None:
    out = OUTPUT_DIR / filename
    await edge_tts.Communicate(text=text, voice=VOICE, rate=RATE, pitch=PITCH).save(str(out))
    print(f"Saved: {out}")


async def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    for filename, text in REACTION_CLIPS.items():
        await generate_clip(filename, text)
    print("\nAll 12 reaction clips generated!")


if __name__ == "__main__":
    asyncio.run(main())
