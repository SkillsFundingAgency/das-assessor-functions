using Microsoft.Extensions.Options;
using System.Collections.Generic;

namespace SFA.DAS.Assessor.Functions.Infrastructure.Options.PrintCertificates
{
    public class EmployerPrintCertificatesOptionsValidator : IValidateOptions<EmployerPrintCertificatesOptions>
    {
        public ValidateOptionsResult Validate(string name, EmployerPrintCertificatesOptions options)
        {
            // empty or absent configuration disables the feature
            if (options?.Employers == null || options.Employers.Count == 0)
            {
                return ValidateOptionsResult.Success;
            }

            // failure messages identify the entry and field only, never the configured address values
            var failures = new List<string>();
            var employerKeys = new HashSet<(long AccountId, string EmployerName)>();

            for (var i = 0; i < options.Employers.Count; i++)
            {
                var employer = options.Employers[i];
                var prefix = $"{EmployerPrintCertificatesOptions.SectionName}:Employers:{i}";

                if (employer == null)
                {
                    failures.Add($"{prefix} must not be empty");
                    continue;
                }

                if (employer.AccountId <= 0)
                {
                    failures.Add($"{prefix}:AccountId must be a positive account id");
                }

                if (string.IsNullOrWhiteSpace(employer.EmployerName))
                {
                    failures.Add($"{prefix}:EmployerName must not be empty");
                }
                else if (employer.AccountId > 0
                    && !employerKeys.Add((employer.AccountId, employer.EmployerName.Trim().ToUpperInvariant())))
                {
                    failures.Add($"{prefix}:AccountId {employer.AccountId} and EmployerName combination is duplicated");
                }

                if (employer.Address == null)
                {
                    failures.Add($"{prefix}:Address must be supplied");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(employer.Address.ContactName))
                {
                    failures.Add($"{prefix}:Address:ContactName must not be empty");
                }

                if (string.IsNullOrWhiteSpace(employer.Address.ContactOrganisation))
                {
                    failures.Add($"{prefix}:Address:ContactOrganisation must not be empty");
                }

                if (string.IsNullOrWhiteSpace(employer.Address.ContactAddLine1))
                {
                    failures.Add($"{prefix}:Address:ContactAddLine1 must not be empty");
                }

                if (string.IsNullOrWhiteSpace(employer.Address.ContactPostCode))
                {
                    failures.Add($"{prefix}:Address:ContactPostCode must not be empty");
                }
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }
    }
}
