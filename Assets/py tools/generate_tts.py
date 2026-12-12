"""
Generate warm Indian-English narration clips for Rain Runner using free edge-tts.

Setup (run once):
    pip install edge-tts

Run from repo root:
    python "Assets/py tools/generate_tts.py"

Outputs .mp3 files into Assets/Audio/ ready for Unity.
Available Indian voices you can try:
    - en-IN-NeerjaExpressiveNeural  (sweet, warm, expressive Indian English female)
    - en-IN-NeerjaNeural            (calm Indian English female)
    - en-IN-PrabhatNeural           (warm Indian English male)
    - te-IN-ShrutiNeural            (Telugu female, for Telugu lines)
"""

import asyncio
from pathlib import Path
import edge_tts

# Change voice here if you want to compare alternatives
VOICE = "en-IN-NeerjaExpressiveNeural"
RATE = "-6%"   # slightly slower for clear, warm storytelling
PITCH = "+2Hz" # slightly softer, brighter tone

# Output folder inside Unity Assets
REPO_ROOT = Path(__file__).resolve().parents[2]
OUTPUT_DIR = REPO_ROOT / "Assets" / "Audio"

# Narration clips to generate
CLIPS = {
    "intro_narration.mp3": (
        "Every mighty river starts with something small. One raindrop falls onto healthy soil, "
        "slips down into hidden aquifers, and gathers into little streams that grow into the Musi. "
        "And when the rains stop, the river doesn't—because living soil holds that rain, "
        "slowly releasing it all through the year."
    ),
    "dry_stretch_tip.mp3": (
        "Summer has arrived and the river is thinning. "
        "Catch the returning trickle from the bank to keep it alive."
    ),
    "bridge_crossed.mp3": (
        "Past the Hyderabad bridge! Now flow on with the Krishna, all the way to the sea."
    ),
    "outro_narration.mp3": (
        "Reaching the ocean was never the real goal. It was the journey—of one tiny raindrop "
        "setting a whole river in motion, quenching villages, towns, and cities even through the "
        "dry summer heat. Because from small beginnings, life keeps flowing. "
        "Now the water rises… and the rain begins again."
    ),
    "retry_encouragement.mp3": (
        "The river ran dry—but every river starts with one drop. Let's try again."
    ),
}


async def generate_clip(filename: str, text: str) -> None:
    output_path = OUTPUT_DIR / filename
    communicate = edge_tts.Communicate(
        text=text,
        voice=VOICE,
        rate=RATE,
        pitch=PITCH,
    )
    await communicate.save(str(output_path))
    print(f"Saved: {output_path}")


async def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    print(f"Using voice: {VOICE} (rate={RATE}, pitch={PITCH})")
    for filename, text in CLIPS.items():
        await generate_clip(filename, text)
    print("\nAll narration clips generated successfully in Assets/Audio/!")


if __name__ == "__main__":
    asyncio.run(main())
