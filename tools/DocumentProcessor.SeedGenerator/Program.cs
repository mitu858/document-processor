using System.Text;

// Writes 10 topic-varied .txt files (>=500 words each) into the target folder.
// Usage:
//   dotnet run --project tools/DocumentProcessor.SeedGenerator -- ./data/documents
// Output path defaults to "./data/documents" if no argument is given.

var outputPath = args.Length > 0 ? args[0] : Path.Combine("data", "documents");
Directory.CreateDirectory(outputPath);

var random = new Random(Seed: 42); // deterministic output for reproducibility

var topics = new (string FileName, string Title, string[] Lexicon)[]
{
    ("01_technology.txt", "Modern software architecture",
        new[] { "architecture", "service", "scalable", "cloud", "api", "container", "deployment", "microservice", "database", "cache", "latency", "throughput", "asynchronous", "event", "queue", "resilient", "observability", "monitoring", "telemetry", "devops", "pipeline", "container", "kubernetes", "runtime", "backend", "frontend", "distributed", "fault", "tolerance", "replication" }),

    ("02_history.txt", "Chronicles of ancient civilizations",
        new[] { "empire", "kingdom", "emperor", "dynasty", "century", "conquest", "battle", "alliance", "treaty", "trade", "commerce", "route", "caravan", "silk", "bronze", "iron", "scribe", "chronicle", "manuscript", "parchment", "ruins", "temple", "monument", "philosopher", "senate", "republic", "legion", "citizen", "tribute", "barbarian" }),

    ("03_science.txt", "Foundations of modern physics",
        new[] { "quantum", "particle", "wave", "energy", "momentum", "observation", "experiment", "hypothesis", "theory", "relativity", "spacetime", "gravity", "mass", "acceleration", "electron", "photon", "nucleus", "orbital", "frequency", "wavelength", "entanglement", "interference", "measurement", "uncertainty", "superposition", "equation", "constant", "derivation", "calculation", "prediction" }),

    ("04_cooking.txt", "Kitchen fundamentals and techniques",
        new[] { "simmer", "roast", "saute", "braise", "deglaze", "season", "marinate", "knead", "whisk", "fold", "reduce", "render", "caramelize", "blanch", "poach", "grate", "chop", "mince", "dice", "julienne", "stock", "broth", "sauce", "reduction", "emulsion", "vinaigrette", "aromatic", "herb", "spice", "salt" }),

    ("05_travel.txt", "A traveler's notebook across continents",
        new[] { "mountain", "coast", "village", "border", "harbor", "train", "ferry", "ticket", "station", "highway", "desert", "forest", "market", "plaza", "cathedral", "museum", "palace", "bridge", "river", "valley", "passport", "currency", "language", "customs", "guide", "itinerary", "backpack", "hostel", "landscape", "horizon" }),

    ("06_music.txt", "Elements of music theory and performance",
        new[] { "melody", "harmony", "rhythm", "tempo", "measure", "note", "chord", "scale", "interval", "cadence", "composition", "arrangement", "orchestra", "ensemble", "conductor", "violin", "piano", "percussion", "woodwind", "brass", "sonata", "symphony", "concerto", "movement", "fugue", "motif", "improvisation", "counterpoint", "dynamics", "articulation" }),

    ("07_sports.txt", "The making of athletes and teams",
        new[] { "training", "discipline", "tactics", "strategy", "coach", "captain", "team", "player", "match", "season", "championship", "tournament", "stadium", "fans", "rivalry", "victory", "defeat", "endurance", "strength", "speed", "agility", "recovery", "nutrition", "injury", "physiotherapy", "preparation", "warmup", "technique", "formation", "defense" }),

    ("08_finance.txt", "Principles of personal and corporate finance",
        new[] { "capital", "investment", "portfolio", "diversification", "equity", "bond", "dividend", "interest", "principal", "compound", "risk", "return", "valuation", "liquidity", "market", "volatility", "asset", "liability", "balance", "statement", "cashflow", "revenue", "expense", "profit", "margin", "forecast", "budget", "tax", "inflation", "rate" }),

    ("09_nature.txt", "Observations from the natural world",
        new[] { "forest", "canopy", "undergrowth", "species", "biodiversity", "ecosystem", "predator", "prey", "habitat", "migration", "adaptation", "evolution", "nest", "burrow", "river", "delta", "wetland", "savanna", "tundra", "reef", "coral", "insect", "mammal", "bird", "reptile", "amphibian", "plant", "seedling", "pollination", "fungi" }),

    ("10_literature.txt", "Reflections on storytelling and craft",
        new[] { "narrative", "character", "protagonist", "antagonist", "plot", "conflict", "resolution", "voice", "perspective", "metaphor", "simile", "imagery", "setting", "theme", "motif", "dialogue", "tension", "suspense", "climax", "revision", "draft", "style", "cadence", "rhythm", "clause", "sentence", "paragraph", "chapter", "verse", "prose" })
};

foreach (var (fileName, title, lexicon) in topics)
{
    var filePath = Path.Combine(outputPath, fileName);
    await File.WriteAllTextAsync(filePath, GenerateDocument(title, lexicon, random));
    Console.WriteLine($"Wrote {filePath}");
}

Console.WriteLine($"\nDone. Generated {topics.Length} documents in {Path.GetFullPath(outputPath)}.");

// Produces ~500-700 words of topically coherent prose. Not pretty literature,
// but varied enough to exercise the analyzer (frequency, summary, batching).
static string GenerateDocument(string title, string[] topicLexicon, Random random)
{
    var connectors = new[]
    {
        "in practice", "by contrast", "for example", "over time",
        "in the end", "as a result", "more importantly", "on closer inspection"
    };

    var sb = new StringBuilder();
    sb.AppendLine(title);
    sb.AppendLine(new string('=', title.Length));
    sb.AppendLine();

    var totalWordsTarget = random.Next(520, 680);
    var wordsWritten = 0;
    var paragraph = new StringBuilder();
    var sentencesInParagraph = 0;

    while (wordsWritten < totalWordsTarget)
    {
        var sentenceLength = random.Next(10, 22);
        var sentence = BuildSentence(topicLexicon, connectors, random, sentenceLength);
        paragraph.Append(sentence);
        paragraph.Append(' ');
        wordsWritten += sentenceLength;
        sentencesInParagraph++;

        if (sentencesInParagraph >= random.Next(4, 7))
        {
            sb.AppendLine(paragraph.ToString().TrimEnd());
            sb.AppendLine();
            paragraph.Clear();
            sentencesInParagraph = 0;
        }
    }

    if (paragraph.Length > 0) sb.AppendLine(paragraph.ToString().TrimEnd());
    return sb.ToString();
}

static string BuildSentence(string[] lexicon, string[] connectors, Random random, int wordCount)
{
    var filler = new[]
    {
        "when", "where", "while", "through", "beyond", "within", "across",
        "despite", "because", "although", "since", "unless", "until",
        "remains", "becomes", "reveals", "requires", "shapes", "guides",
        "demands", "supports", "reflects", "connects", "balances", "defines",
        "between", "among", "against", "behind", "above", "below",
        "careful", "subtle", "sudden", "steady", "ancient", "modern",
        "the", "a", "an", "of", "and", "or", "with", "in", "on", "for"
    };

    var words = new List<string>(wordCount);
    if (random.NextDouble() < 0.25) words.Add(Capitalize(connectors[random.Next(connectors.Length)]));

    for (var i = 0; i < wordCount; i++)
    {
        var pool = random.NextDouble() < 0.5 ? lexicon : filler;
        words.Add(pool[random.Next(pool.Length)]);
    }

    if (words.Count > 0)
    {
        words[0] = Capitalize(words[0]);
    }

    return string.Join(' ', words) + ".";
}

static string Capitalize(string s)
    => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];
