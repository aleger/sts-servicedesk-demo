using StsServiceDesk.Domain;
using StsServiceDesk.Domain.Entities;
using StsServiceDesk.Domain.Quotes;

namespace StsServiceDesk.Api.UnitTests;

public sealed class QuoteTransitionTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Approve_moves_a_draft_with_lines_to_approved()
    {
        var quote = Draft();

        quote.Approve(Now);

        Assert.Equal(QuoteStatus.Approved, quote.Status);
        Assert.Equal(Now, quote.ApprovedAt);
        Assert.Equal(1030.00m, quote.Total);
    }

    [Fact]
    public void Approve_rejects_a_second_approval()
    {
        var quote = Draft();
        quote.Approve(Now);

        var error = Assert.Throws<InvalidQuoteTransitionException>(() => quote.Approve(Now.AddMinutes(1)));

        Assert.Contains("Approved", error.Message, StringComparison.Ordinal);
        Assert.Equal(QuoteStatus.Approved, quote.Status);
    }

    [Fact]
    public void Send_rejects_a_draft_that_has_not_been_approved()
    {
        var quote = Draft();

        var error = Assert.Throws<InvalidQuoteTransitionException>(() => quote.Send(Now));

        Assert.Contains("Draft", error.Message, StringComparison.Ordinal);
        Assert.Equal(QuoteStatus.Draft, quote.Status);
        Assert.Null(quote.SentAt);
    }

    [Fact]
    public void Send_accept_and_reject_follow_the_graph()
    {
        var accepted = Draft();
        accepted.Approve(Now);
        accepted.Send(Now.AddHours(1));
        accepted.Accept(Now.AddDays(1));
        Assert.Equal(QuoteStatus.Accepted, accepted.Status);
        Assert.Throws<InvalidQuoteTransitionException>(() => accepted.Reject(Now.AddDays(2)));

        var rejected = Draft();
        rejected.Approve(Now);
        rejected.Send(Now);
        rejected.Reject(Now.AddHours(2));
        Assert.Equal(QuoteStatus.Rejected, rejected.Status);
        Assert.Equal(Now.AddHours(2), rejected.DecidedAt);
    }

    [Fact]
    public void Replace_lines_rejects_a_quote_that_has_left_draft()
    {
        var quote = Draft();
        quote.Approve(Now);

        Assert.Throws<InvalidQuoteTransitionException>(() =>
            quote.ReplaceLines([new QuoteLineDraft(QuoteLineKind.Part, "Extra lamp", 1, 10m)]));
    }

    [Fact]
    public void Approve_rejects_a_quote_with_no_lines()
    {
        var quote = Quote.CreateDraft(
            Guid.NewGuid(),
            "Q-EMPTY",
            Guid.NewGuid(),
            workOrderId: null,
            notes: null,
            createdByStaffId: Guid.NewGuid(),
            Now,
            []);
        quote.ReplaceLines([]);

        var error = Assert.Throws<InvalidQuoteTransitionException>(() => quote.Approve(Now));

        Assert.Contains("line", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(QuoteStatus.Draft, quote.Status);
    }

    private static Quote Draft() =>
        Quote.CreateDraft(
            Guid.NewGuid(),
            "Q-TEST-0001",
            Guid.NewGuid(),
            workOrderId: null,
            notes: null,
            createdByStaffId: Guid.NewGuid(),
            Now,
            [new QuoteLineDraft(QuoteLineKind.Part, "Lamp kit", 1, 840m), new QuoteLineDraft(QuoteLineKind.Labor, "Swap", 2, 95m)]);
}
