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
                ValidateEmployer(options.Employers[i], i, employerKeys, failures);
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }

        private static void ValidateEmployer(
            EmployerPrintEmployerOptions employer,
            int index,
            HashSet<(long AccountId, string EmployerName)> employerKeys,
            List<string> failures)
        {
            var prefix = $"{EmployerPrintCertificatesOptions.SectionName}:Employers:{index}";

            if (employer == null)
            {
                failures.Add($"{prefix} must not be empty");
                return;
            }

            ValidateEmployerIdentity(employer, prefix, employerKeys, failures);
            ValidateEmployerAddress(employer.Address, prefix, failures);
        }

        private static void ValidateEmployerIdentity(
            EmployerPrintEmployerOptions employer,
            string prefix,
            HashSet<(long AccountId, string EmployerName)> employerKeys,
            List<string> failures)
        {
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
        }

        private static void ValidateEmployerAddress(
            EmployerPrintAddressOptions address,
            string prefix,
            List<string> failures)
        {
            if (address == null)
            {
                failures.Add($"{prefix}:Address must be supplied");
                return;
            }

            if (string.IsNullOrWhiteSpace(address.ContactName))
            {
                failures.Add($"{prefix}:Address:ContactName must not be empty");
            }

            if (string.IsNullOrWhiteSpace(address.ContactOrganisation))
            {
                failures.Add($"{prefix}:Address:ContactOrganisation must not be empty");
            }

            if (string.IsNullOrWhiteSpace(address.ContactAddLine1))
            {
                failures.Add($"{prefix}:Address:ContactAddLine1 must not be empty");
            }

            if (string.IsNullOrWhiteSpace(address.ContactPostCode))
            {
                failures.Add($"{prefix}:Address:ContactPostCode must not be empty");
            }
        }
    }
}
