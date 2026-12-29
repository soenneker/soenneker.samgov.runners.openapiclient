using System;
using System.IO;
using System.Text.Json.Nodes;
using YamlDotNet.RepresentationModel;

namespace Soenneker.SamGov.Runners.OpenApiClient.Utils;

internal static class SamGovSpecification
{
    // GSA publishes a Swagger path and unrelated account definitions rather than a complete document.
    public static JsonObject Parse(string source)
    {
        var yaml = new YamlStream();
        yaml.Load(new StringReader(source));
        var path = (YamlMappingNode)yaml.Documents[0].RootNode["/v2/search"]["get"];
        JsonObject document = JsonNode.Parse("""
            {
              "openapi":"3.0.3",
              "info":{"title":"SAM.gov Contract Opportunities","version":"2.0"},
              "servers":[{"url":"https://api.sam.gov/opportunities"}],
              "security":[{"ApiKey":[]}],
              "components":{"securitySchemes":{"ApiKey":{"type":"apiKey","in":"query","name":"api_key"}}},
              "paths":{"/v2/search":{"get":{"operationId":"searchOpportunities","parameters":[],
                "responses":{"200":{"description":"Search results","content":{"application/json":{"schema":{"$ref":"#/components/schemas/OpportunityPage"}}}}}
              }}}
            }
            """)!.AsObject();

        document["components"]!["schemas"] = JsonNode.Parse(Schemas);
        JsonNode operation = document["paths"]!["/v2/search"]!["get"]!;
        JsonArray parameters = operation["parameters"]!.AsArray();
        foreach (YamlMappingNode parameter in (YamlSequenceNode)path["parameters"])
        {
            string name = parameter["name"].ToString();
            if (name == "api_key")
                continue;

            string type = parameter["type"].ToString();
            var schema = new JsonObject { ["type"] = type };
            if (type == "array")
                schema["items"] = new JsonObject { ["type"] = parameter["items"]["type"].ToString() };

            parameters.Add((JsonNode)new JsonObject
            {
                ["name"] = name, ["in"] = "query", ["schema"] = schema,
                ["required"] = name is "postedFrom" or "postedTo" || bool.Parse(parameter["required"].ToString()),
                ["description"] = parameter["description"].ToString()
            });
        }

        foreach (var response in (YamlMappingNode)path["responses"])
        {
            string code = response.Key.ToString();
            if (code != "200")
                operation["responses"]![code] = new JsonObject { ["description"] = response.Value["description"].ToString() };
        }

        return document;
    }

    // The fragment describes the response only as "object". These are the fields from GSA's v2 response table.
    private const string Schemas = """
        {
          "Awardee": {
            "type": "object",
            "properties": {
              "name": {
                "type": "string"
              },
              "ueiSAM": {
                "type": "string"
              },
              "duns": {
                "type": "string"
              },
              "locationName": {
                "type": "string"
              }
            }
          },
          "Award": {
            "type": "object",
            "properties": {
              "date": {
                "type": "string"
              },
              "number": {
                "type": "string"
              },
              "amount": {
                "type": "string"
              },
              "awardee": {
                "$ref": "#/components/schemas/Awardee"
              }
            }
          },
          "Contact": {
            "type": "object",
            "properties": {
              "type": {
                "type": "string"
              },
              "title": {
                "type": "string"
              },
              "fullName": {
                "type": "string"
              },
              "email": {
                "type": "string"
              },
              "phone": {
                "type": "string"
              },
              "fax": {
                "type": "string"
              }
            }
          },
          "Opportunity": {
            "type": "object",
            "properties": {
              "noticeId": {
                "type": "string"
              },
              "title": {
                "type": "string"
              },
              "solicitationNumber": {
                "type": "string"
              },
              "fullParentPathName": {
                "type": "string"
              },
              "fullParentPathCode": {
                "type": "string"
              },
              "postedDate": {
                "type": "string"
              },
              "type": {
                "type": "string"
              },
              "baseType": {
                "type": "string"
              },
              "archiveType": {
                "type": "string"
              },
              "archiveDate": {
                "type": "string"
              },
              "typeOfSetAsideDescription": {
                "type": "string"
              },
              "typeOfSetAside": {
                "type": "string"
              },
              "responseDeadLine": {
                "type": "string"
              },
              "naicsCode": {
                "type": "string"
              },
              "classificationCode": {
                "type": "string"
              },
              "active": {
                "type": "string"
              },
              "description": {
                "type": "string"
              },
              "uiLink": {
                "type": "string"
              },
              "organizationType": {
                "type": "string"
              },
              "award": {
                "$ref": "#/components/schemas/Award"
              },
              "resourceLinks": {
                "type": "array",
                "items": {
                  "type": "string"
                }
              },
              "pointOfContact": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/Contact"
                }
              }
            }
          },
          "Link": {
            "type": "object",
            "properties": {
              "rel": {
                "type": "string"
              },
              "href": {
                "type": "string"
              }
            }
          },
          "OpportunityPage": {
            "type": "object",
            "properties": {
              "totalRecords": {
                "type": "integer",
                "format": "int64"
              },
              "limit": {
                "type": "integer",
                "format": "int64"
              },
              "offset": {
                "type": "integer",
                "format": "int64"
              },
              "opportunitiesData": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/Opportunity"
                }
              },
              "links": {
                "type": "array",
                "items": {
                  "$ref": "#/components/schemas/Link"
                }
              }
            }
          }
        }
        """;
}
