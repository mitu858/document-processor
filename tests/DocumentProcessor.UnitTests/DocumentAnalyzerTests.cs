using DocumentProcessor.Application.Services;
using FluentAssertions;
using Xunit;

namespace DocumentProcessor.UnitTests;

public class DocumentAnalyzerTests
{
    private readonly DocumentAnalyzer _sut = new();

    [Fact]
    public void AnalyzeDocument_counts_words_lines_and_characters()
    {
        var content = "Hello world.\nThis is a test document with several words.";

        var result = _sut.AnalyzeDocument("doc.txt", content);

        result.TotalWords.Should().Be(10);
        result.TotalLines.Should().Be(2);
        result.TotalCharacters.Should().Be(content.Length);
        result.FilesProcessed.Should().ContainSingle().Which.Should().Be("doc.txt");
    }

    [Fact]
    public void AnalyzeDocument_excludes_common_stop_words_from_frequencies()
    {
        var content = "The quick brown fox jumps over the lazy dog. The fox is quick.";

        var result = _sut.AnalyzeDocument("fox.txt", content);

        // "the", "is", "over" are stop words and should not appear in frequencies
        result.WordFrequencies.Should().NotContainKey("the");
        result.WordFrequencies.Should().NotContainKey("is");
        result.WordFrequencies.Should().ContainKey("fox").WhoseValue.Should().Be(2);
        result.WordFrequencies.Should().ContainKey("quick").WhoseValue.Should().Be(2);
    }

    [Fact]
    public void AnalyzeDocument_produces_summary_with_first_sentences()
    {
        var content = "First sentence here. Second sentence here. Third sentence.";

        var result = _sut.AnalyzeDocument("s.txt", content);

        result.Summary.Should().StartWith("First sentence here.");
        result.Summary.Should().Contain("Second sentence here.");
        result.Summary.Should().NotContain("Third sentence");
    }

    [Fact]
    public void AnalyzeBatch_merges_results_across_documents()
    {
        var batch = new[]
        {
            ("a.txt", "Cat sat on the mat."),
            ("b.txt", "The cat chased the mouse.")
        };

        var result = _sut.AnalyzeBatch(batch);

        result.FilesProcessed.Should().BeEquivalentTo(new[] { "a.txt", "b.txt" });
        result.WordFrequencies["cat"].Should().Be(2);
        result.WordFrequencies.Should().NotContainKey("the"); // stop word
    }

    [Fact]
    public void GetMostFrequentWords_returns_top_N_ordered_by_count()
    {
        var content = "alpha alpha alpha beta beta gamma";

        var result = _sut.AnalyzeDocument("f.txt", content);
        var top = result.GetMostFrequentWords(2);

        top.Should().HaveCount(2);
        top[0].Should().Be("alpha");
        top[1].Should().Be("beta");
    }

    [Fact]
    public void AnalyzeDocument_handles_empty_content_gracefully()
    {
        var result = _sut.AnalyzeDocument("empty.txt", string.Empty);

        result.TotalWords.Should().Be(0);
        result.TotalLines.Should().Be(0);
        result.TotalCharacters.Should().Be(0);
        result.WordFrequencies.Should().BeEmpty();
    }
}
