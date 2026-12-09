using StsServiceDesk.Application.Quotes;

namespace StsServiceDesk.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/quotes")]
public sealed class QuoteSearchController : ControllerBase
{
    private readonly QuoteSearchService _search;

    public QuoteSearchController(QuoteSearchService search)
    {
        _search = search;
    }

    [HttpGet("search")]
    public ActionResult<IReadOnlyList<QuoteSummary>> Search([FromQuery] string? term)
    {
        return Ok(_search.Search(term ?? string.Empty));
    }
}
