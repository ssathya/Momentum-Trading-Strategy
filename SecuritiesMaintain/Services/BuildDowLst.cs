using HtmlAgilityPack;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Models;

namespace SecuritiesMaintain.Services;

internal class BuildDowLst(IConfiguration configuration, ILogger<BuildDowLst> logger, HttpClient client)
: IBuildDowLst
{
    private const string tableDataTag = ".//td";
    private const string tableRootNode = """//*[@id="constituents"]""";
    private const string tableRowTag = ".//tr";
    private readonly HttpClient client = client;
    private readonly IConfiguration configuration = configuration;
    private readonly ILogger<BuildDowLst> logger = logger;

    public async Task<List<IndexComponent>?> GetListAsync()
    {
        List<IndexComponent> extractedValues = [];
        string? url = configuration.GetValue<string>("Dow30URL");
        if (url is null)
        {
            logger.LogError("Could not get DOW30URL URL from configuration");
            return null;
        }
        client.DefaultRequestHeaders.Add("User-Agent", "SecuritiesMaintain-1.0");
        var pageContent = await client.GetStringAsync(url);
        if (string.IsNullOrEmpty(pageContent))
        {
            logger.LogError($"Failed to get content from {url}");
            return null;
        }
        HtmlDocument doc = new();
        doc.LoadHtml(pageContent);
        var table = doc.DocumentNode.SelectSingleNode(tableRootNode);
        if (table is null)
        {
            logger.LogError($"Parsing error: constituents table not found; URL = {url}");
            return null;
        }
        var rows = table.SelectNodes(tableRowTag);
        if (rows is null || rows.Count == 0)
        {
            logger.LogError($"Parsing error: no rows found; URL = {url}");
            return null;
        }
        foreach (var row in rows)
        {
            IndexComponent? component = ExtractValueFromRow(row);
            if (component is not null)
            {
                extractedValues.Add(component);
            }
        }
        return extractedValues;
    }

    // Columns: Company | Exchange | Symbol | ISIN | Sector | Date added | Notes
    // Header row uses <th> only, so it has no <td> cells and is skipped.
    private static IndexComponent? ExtractValueFromRow(HtmlNode row)
    {
        var cells = row.SelectNodes(tableDataTag);
        if (cells is null || cells.Count < 3)
        {
            return null;
        }
        IndexComponent component = new()
        {
            CompanyName = cells[0].InnerText.Trim(),
            Ticker = cells[2].InnerText.Trim(),
            Sector = string.Empty,
            SubSector = string.Empty,
            DowWeight = 0
        };
        component.ListedIndexes |= IndexNames.Dow;
        component.CleanUpValues();
        return component;
    }
}
