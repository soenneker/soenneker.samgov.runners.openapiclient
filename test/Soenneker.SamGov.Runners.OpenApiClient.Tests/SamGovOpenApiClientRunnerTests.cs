using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Soenneker.SamGov.Runners.OpenApiClient.Utils;

namespace Soenneker.SamGov.Runners.OpenApiClient.Tests;

public sealed class SamGovOpenApiClientRunnerTests
{
    [Test]
    public async Task WrapsSearchAndKeepsCredentialsOutOfQueryModels()
    {
        JsonObject document = SamGovSpecification.Parse("""
            /v2/search:
              get:
                parameters:
                  - {name: api_key, type: string, required: true}
                  - {name: ptype, type: array, required: false, description: Procurement, items: {type: string}}
                responses:
                  '200': {description: OK}
                  '403': {description: Forbidden}
            """);
        JsonNode operation = document["paths"]!["/v2/search"]!["get"]!;
        await Assert.That(operation["parameters"]!.AsArray().Count).IsEqualTo(1);
        await Assert.That(operation["parameters"]![0]!["schema"]!["items"]!["type"]!.GetValue<string>()).IsEqualTo("string");
        await Assert.That(operation["responses"]!["403"]).IsNotNull();
        await Assert.That(document["components"]!["securitySchemes"]!["ApiKey"]!["name"]!.GetValue<string>()).IsEqualTo("api_key");
    }
}
