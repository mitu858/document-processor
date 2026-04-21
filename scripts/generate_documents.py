#!/usr/bin/env python3
"""Mirror of the C# DocumentProcessor.SeedGenerator. Generates 10 varied .txt files.
The C# version is the canonical generator for the deliverable; this copy exists only
so we could produce the output in this environment without running dotnet.
"""
import os
import random
import sys

random.seed(42)

TOPICS = [
    ("01_technology.txt", "Modern software architecture",
     ["architecture", "service", "scalable", "cloud", "api", "container", "deployment", "microservice", "database", "cache", "latency", "throughput", "asynchronous", "event", "queue", "resilient", "observability", "monitoring", "telemetry", "devops", "pipeline", "container", "kubernetes", "runtime", "backend", "frontend", "distributed", "fault", "tolerance", "replication"]),
    ("02_history.txt", "Chronicles of ancient civilizations",
     ["empire", "kingdom", "emperor", "dynasty", "century", "conquest", "battle", "alliance", "treaty", "trade", "commerce", "route", "caravan", "silk", "bronze", "iron", "scribe", "chronicle", "manuscript", "parchment", "ruins", "temple", "monument", "philosopher", "senate", "republic", "legion", "citizen", "tribute", "barbarian"]),
    ("03_science.txt", "Foundations of modern physics",
     ["quantum", "particle", "wave", "energy", "momentum", "observation", "experiment", "hypothesis", "theory", "relativity", "spacetime", "gravity", "mass", "acceleration", "electron", "photon", "nucleus", "orbital", "frequency", "wavelength", "entanglement", "interference", "measurement", "uncertainty", "superposition", "equation", "constant", "derivation", "calculation", "prediction"]),
    ("04_cooking.txt", "Kitchen fundamentals and techniques",
     ["simmer", "roast", "saute", "braise", "deglaze", "season", "marinate", "knead", "whisk", "fold", "reduce", "render", "caramelize", "blanch", "poach", "grate", "chop", "mince", "dice", "julienne", "stock", "broth", "sauce", "reduction", "emulsion", "vinaigrette", "aromatic", "herb", "spice", "salt"]),
    ("05_travel.txt", "A traveler's notebook across continents",
     ["mountain", "coast", "village", "border", "harbor", "train", "ferry", "ticket", "station", "highway", "desert", "forest", "market", "plaza", "cathedral", "museum", "palace", "bridge", "river", "valley", "passport", "currency", "language", "customs", "guide", "itinerary", "backpack", "hostel", "landscape", "horizon"]),
    ("06_music.txt", "Elements of music theory and performance",
     ["melody", "harmony", "rhythm", "tempo", "measure", "note", "chord", "scale", "interval", "cadence", "composition", "arrangement", "orchestra", "ensemble", "conductor", "violin", "piano", "percussion", "woodwind", "brass", "sonata", "symphony", "concerto", "movement", "fugue", "motif", "improvisation", "counterpoint", "dynamics", "articulation"]),
    ("07_sports.txt", "The making of athletes and teams",
     ["training", "discipline", "tactics", "strategy", "coach", "captain", "team", "player", "match", "season", "championship", "tournament", "stadium", "fans", "rivalry", "victory", "defeat", "endurance", "strength", "speed", "agility", "recovery", "nutrition", "injury", "physiotherapy", "preparation", "warmup", "technique", "formation", "defense"]),
    ("08_finance.txt", "Principles of personal and corporate finance",
     ["capital", "investment", "portfolio", "diversification", "equity", "bond", "dividend", "interest", "principal", "compound", "risk", "return", "valuation", "liquidity", "market", "volatility", "asset", "liability", "balance", "statement", "cashflow", "revenue", "expense", "profit", "margin", "forecast", "budget", "tax", "inflation", "rate"]),
    ("09_nature.txt", "Observations from the natural world",
     ["forest", "canopy", "undergrowth", "species", "biodiversity", "ecosystem", "predator", "prey", "habitat", "migration", "adaptation", "evolution", "nest", "burrow", "river", "delta", "wetland", "savanna", "tundra", "reef", "coral", "insect", "mammal", "bird", "reptile", "amphibian", "plant", "seedling", "pollination", "fungi"]),
    ("10_literature.txt", "Reflections on storytelling and craft",
     ["narrative", "character", "protagonist", "antagonist", "plot", "conflict", "resolution", "voice", "perspective", "metaphor", "simile", "imagery", "setting", "theme", "motif", "dialogue", "tension", "suspense", "climax", "revision", "draft", "style", "cadence", "rhythm", "clause", "sentence", "paragraph", "chapter", "verse", "prose"]),
]

CONNECTORS = ["in practice", "by contrast", "for example", "over time",
              "in the end", "as a result", "more importantly", "on closer inspection"]

FILLER = ["when", "where", "while", "through", "beyond", "within", "across",
          "despite", "because", "although", "since", "unless", "until",
          "remains", "becomes", "reveals", "requires", "shapes", "guides",
          "demands", "supports", "reflects", "connects", "balances", "defines",
          "between", "among", "against", "behind", "above", "below",
          "careful", "subtle", "sudden", "steady", "ancient", "modern",
          "the", "a", "an", "of", "and", "or", "with", "in", "on", "for"]

def build_sentence(lexicon, word_count):
    words = []
    if random.random() < 0.25:
        words.append(random.choice(CONNECTORS).capitalize())
    for _ in range(word_count):
        pool = lexicon if random.random() < 0.5 else FILLER
        words.append(random.choice(pool))
    if words:
        words[0] = words[0].capitalize()
    return " ".join(words) + "."

def generate_document(title, lexicon):
    lines = [title, "=" * len(title), ""]
    total_words_target = random.randint(520, 680)
    words_written = 0
    paragraph = []
    sentences_in_paragraph = 0
    while words_written < total_words_target:
        sentence_length = random.randint(10, 22)
        paragraph.append(build_sentence(lexicon, sentence_length))
        words_written += sentence_length
        sentences_in_paragraph += 1
        if sentences_in_paragraph >= random.randint(4, 7):
            lines.append(" ".join(paragraph))
            lines.append("")
            paragraph = []
            sentences_in_paragraph = 0
    if paragraph:
        lines.append(" ".join(paragraph))
    return "\n".join(lines) + "\n"

def main():
    output_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join("data", "documents")
    os.makedirs(output_path, exist_ok=True)
    for file_name, title, lexicon in TOPICS:
        file_path = os.path.join(output_path, file_name)
        with open(file_path, "w", encoding="utf-8") as f:
            f.write(generate_document(title, lexicon))
        print(f"Wrote {file_path}")
    print(f"\nDone. Generated {len(TOPICS)} documents in {os.path.abspath(output_path)}.")

if __name__ == "__main__":
    main()
