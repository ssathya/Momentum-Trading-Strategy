using HtmlAgilityPack;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Models;

namespace SecuritiesMaintain.Services;

internal class BuildNasdaqLst(IConfiguration configuration, ILogger<BuildNasdaqLst> logger, HttpClient client) : IBuildNasdaqLst
{
    private const string nodeEleToProcess = """//table[@id='constituents']//tr""";

    // Columns: Ticker | Company | ISIN | ICB Industry | ICB Subsector
    private const string tableDataTag = "td";
    private const string tableHeaderTag = "th";
    private readonly HttpClient client = client;
    private readonly IConfiguration configuration = configuration;
    private readonly ILogger<BuildNasdaqLst> logger = logger;

    public async Task<List<IndexComponent>?> GetListAsync()
    {
        List<IndexComponent>? extractedValues = [];
        string? url = configuration.GetValue<string>("Nasdaq100URL");
        if (url is null)
        {
            logger.LogError("Could not get NASDAQ100 URL from configuration");
            return null;
        }
        client.DefaultRequestHeaders.Add("User-Agent", "SecuritiesMaintain-1.0");
        var pageContent = await client.GetStringAsync(url);
        if (string.IsNullOrEmpty(pageContent))
        {
            logger.LogError($"Failed to get content from {url}");
            return null;
        }
        HtmlDocument htmlDocument = new();
        htmlDocument.LoadHtml(pageContent);
        HtmlNodeCollection nodes = htmlDocument.DocumentNode.SelectNodes(nodeEleToProcess);
        if (nodes == null || nodes.Count == 0)
        {
            logger.LogCritical($"Parsing error; URL = {url}");
            return null;
        }
        foreach (var node in nodes)
        {
            if (node.SelectSingleNode(tableHeaderTag) != null)
            {
                logger.LogInformation($"Skipping row {node.InnerHtml}");
                continue;
            }
            IndexComponent component = ExtractFirmFromNode(node);
            extractedValues.Add(component);
        }
        return extractedValues;
    }

    private static IndexComponent ExtractFirmFromNode(HtmlNode node)
    {
        int index = 0;
        IndexComponent component = new();
        foreach (HtmlNode col in node.SelectNodes(tableDataTag))
        {
            switch (index)
            {
                case 1:
                    component.CompanyName = col.InnerText;
                    break;

                case 0:
                    component.Ticker = col.InnerText;
                    break;

                case 3:
                    component.Sector = col.InnerText;
                    break;

                case 4:
                    component.SubSector = col.InnerText;
                    break;

                default:
                    break;
            }
            index++;
        }
        component.CleanUpValues();
        component.ListedIndexes |= IndexNames.Nasdaq;
        return component;
    }
}