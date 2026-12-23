using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace SFA.DAS.Assessor.Functions.ExternalApis.Assessor.Types
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum FirstPrintSendTo
    {
        None = 0,
        Apprentice = 1,
        Employer = 2
    }

    public class FirstPrintAddress
    {
        public string ContactName { get; set; }
        public string ContactOrganisation { get; set; }
        public string ContactAddLine1 { get; set; }
        public string ContactAddLine2 { get; set; }
        public string ContactAddLine3 { get; set; }
        public string ContactAddLine4 { get; set; }
        public string ContactPostCode { get; set; }
    }

    public class FirstPrintRequest
    {
        public FirstPrintSendTo SendTo { get; set; }
        public string PrintRequestedBy { get; set; }
        public DateTime PrintRequestedAt { get; set; }
        public FirstPrintAddress Address { get; set; }
    }
}
