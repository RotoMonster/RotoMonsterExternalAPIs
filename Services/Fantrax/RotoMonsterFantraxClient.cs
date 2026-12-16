using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RotoMonsterExternalAPIs.Client.Services.Fantrax
{
    public class RotoMonsterFantraxClient
    {
        public const string KeyPlaceholder = "{apiKey}";

        private readonly HttpClient _http;

        public RotoMonsterFantraxClient(HttpClient http)
        {
            _http = http;
        }

        public RotoMonsterFantraxClient(string baseUrl, string apiKey = "", int timeoutSeconds = 60)
            : this(Build(baseUrl, apiKey, timeoutSeconds))
        {
        }

        private static HttpClient Build(string baseUrl, string apiKey, int timeoutSeconds)
        {
            var client = new HttpClient
            {
                BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
                Timeout = TimeSpan.FromSeconds(timeoutSeconds)
            };

            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                client.DefaultRequestHeaders.Add("X-API-Key", apiKey);
            }

            return client;
        }

        public async Task<string> GetAsync(string fantraxUrl, CancellationToken ct = default(CancellationToken))
        {
            using (var response = await _http.GetAsync(BuildPath(fantraxUrl), ct).ConfigureAwait(false))
            {
                return await Read(response).ConfigureAwait(false);
            }
        }

        public async Task<string> PostAsync(string fantraxUrl, string json, CancellationToken ct = default(CancellationToken))
        {
            using (var content = new StringContent(json ?? "", Encoding.UTF8, "application/json"))
            using (var response = await _http.PostAsync(BuildPath(fantraxUrl), content, ct).ConfigureAwait(false))
            {
                return await Read(response).ConfigureAwait(false);
            }
        }

        public string Get(string fantraxUrl)
        {
            return Task.Run(() => GetAsync(fantraxUrl)).GetAwaiter().GetResult();
        }

        public string Post(string fantraxUrl, string json)
        {
            return Task.Run(() => PostAsync(fantraxUrl, json)).GetAwaiter().GetResult();
        }

        private static string BuildPath(string fantraxUrl)
        {
            return "api/fantrax?url=" + Uri.EscapeDataString(fantraxUrl);
        }

        private static async Task<string> Read(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new RotoMonsterFantraxException((int)response.StatusCode, body);
            }

            return body;
        }
    }
}
