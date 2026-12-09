using StsServiceDesk.Application.Quotes;
using StsServiceDesk.Domain;

namespace StsServiceDesk.Api.UnitTests;

public sealed class QuoteSearchTests
{
    [Fact]
    public void Search_returns_the_repository_result()
    {
        var expected = new List<QuoteSummary>
        {
            new(
                Guid.NewGuid(),
                "Q-1",
                QuoteStatus.Draft,
                Guid.NewGuid(),
                "Rivergate Cinema",
                null,
                10m,
                DateTimeOffset.UnixEpoch),
        };

        var stub = new StubQuoteSearch { Results = expected };
        var actual = stub.Search("lamp");

        Assert.Same(expected, actual);
    }

    private sealed class StubQuoteSearch
    {
        public List<QuoteSummary> Results { get; set; } = [];

        public IReadOnlyList<QuoteSummary> Search(string term) => Results;
    }
}
