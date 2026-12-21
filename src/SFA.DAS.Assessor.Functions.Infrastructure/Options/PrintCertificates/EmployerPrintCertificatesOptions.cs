using System.Collections.Generic;

namespace SFA.DAS.Assessor.Functions.Infrastructure.Options.PrintCertificates
{
    public class EmployerPrintCertificatesOptions
    {
        public const string SectionName = "EmployerPrintCertificates";

        public List<EmployerPrintEmployerOptions> Employers { get; set; } = new List<EmployerPrintEmployerOptions>();
    }

    public class EmployerPrintEmployerOptions
    {
        public long AccountId { get; set; }

        public string EmployerName { get; set; }

        public EmployerPrintAddressOptions Address { get; set; }
    }

    public class EmployerPrintAddressOptions
    {
        public string ContactName { get; set; }
        public string ContactOrganisation { get; set; }
        public string ContactAddLine1 { get; set; }
        public string ContactAddLine2 { get; set; }
        public string ContactAddLine3 { get; set; }
        public string ContactAddLine4 { get; set; }
        public string ContactPostCode { get; set; }
    }
}
