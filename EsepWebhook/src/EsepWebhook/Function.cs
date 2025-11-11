using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Amazon.Lambda.Core;
using Amazon.Lambda.APIGatewayEvents;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EsepWebhook
{
    public class Function
    {
        private static readonly HttpClient httpClient = new HttpClient();

        public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
        {

            string body = request?.Body ?? string.Empty;
            JObject payload = null;

            try
            {
                if (!string.IsNullOrWhiteSpace(body))
                {
                    payload = JObject.Parse(body);
                }
            }
            catch (Exception ex)
            {
                context.Logger.LogError($"JSON parse error: {ex}");
            }

            // action + issue.html_url
            string action = payload?["action"]?.ToString();
            string issueUrl = payload?["issue"]?["html_url"]?.ToString();

            string text;
            if (!string.IsNullOrEmpty(issueUrl) && string.Equals(action, "opened", StringComparison.OrdinalIgnoreCase))
            {
                text = $"Issue Created: {issueUrl}";
            }
            else if (!string.IsNullOrEmpty(issueUrl) && !string.IsNullOrEmpty(action))
            {
                text = $"Issue {action}: {issueUrl}";
            }
            else if (!string.IsNullOrEmpty(issueUrl))
            {
                text = $"Issue event received: {issueUrl}";
            }
            else
            {
                text = "Issue event received, but no URL found.";
            }

            //send to slack
            string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");
            if (!string.IsNullOrWhiteSpace(slackUrl))
            {
                try
                {
                    var slackPayload = new { text };
                    var content = new StringContent(JsonConvert.SerializeObject(slackPayload), Encoding.UTF8, "application/json");
                    var resp = await httpClient.PostAsync(slackUrl, content);
                    context.Logger.LogInformation($"Posted to Slack, status: {(int)resp.StatusCode}");
                }
                catch (Exception ex)
                {
                    context.Logger.LogError($"Post to Slack failed: {ex}");
                }
            }
            else
            {
                context.Logger.LogWarning("SLACK_URL is not set.");
            }

            // just return 200 to mark success incase github try again
            return new APIGatewayProxyResponse
            {
                StatusCode = 200,
                Body = "OK",
                Headers = new Dictionary<string, string> { { "Content-Type", "text/plain" } }
            };
        }
    }
}
