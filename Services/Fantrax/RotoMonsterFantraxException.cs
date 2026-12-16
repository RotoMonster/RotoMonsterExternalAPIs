using System;

namespace RotoMonsterExternalAPIs.Client.Services.Fantrax
{
    public class RotoMonsterFantraxException : Exception
    {
        public int StatusCode { get; }

        public string Body { get; }

        public RotoMonsterFantraxException(int statusCode, string body)
            : base("RotoMonsterFantrax returned " + statusCode + ": " + body)
        {
            StatusCode = statusCode;
            Body = body;
        }
    }
}
