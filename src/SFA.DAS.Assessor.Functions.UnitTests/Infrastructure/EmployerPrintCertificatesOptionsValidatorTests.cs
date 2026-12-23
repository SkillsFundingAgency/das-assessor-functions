using FluentAssertions;
using NUnit.Framework;
using SFA.DAS.Assessor.Functions.Infrastructure.Options.PrintCertificates;
using System.Collections.Generic;
using System.Linq;

namespace SFA.DAS.Assessor.Functions.UnitTests.Infrastructure
{
    public class EmployerPrintCertificatesOptionsValidatorTests
    {
        private readonly EmployerPrintCertificatesOptionsValidator _sut = new EmployerPrintCertificatesOptionsValidator();

        private static EmployerPrintEmployerOptions ValidEmployer(long accountId = 1, string employerName = "Employer") => new EmployerPrintEmployerOptions
        {
            AccountId = accountId,
            EmployerName = employerName,
            Address = new EmployerPrintAddressOptions
            {
                ContactName = "Name",
                ContactOrganisation = "Organisation",
                ContactAddLine1 = "Line 1",
                ContactPostCode = "AB1 2CD"
            }
        };

        private static EmployerPrintCertificatesOptions Options(params EmployerPrintEmployerOptions[] employers) =>
            new EmployerPrintCertificatesOptions { Employers = employers.ToList() };

        [Test]
        public void Validate_WhenConfigurationIsAbsent_Succeeds()
        {
            _sut.Validate(null, null).Succeeded.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenEmployersAreEmpty_Succeeds()
        {
            _sut.Validate(null, new EmployerPrintCertificatesOptions { Employers = new List<EmployerPrintEmployerOptions>() })
                .Succeeded.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenEmployersCollectionIsAbsent_Succeeds()
        {
            _sut.Validate(null, new EmployerPrintCertificatesOptions { Employers = null })
                .Succeeded.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenEmployersAreValid_Succeeds()
        {
            _sut.Validate(null, Options(ValidEmployer(1, "Employer A"), ValidEmployer(2, "Employer B"))).Succeeded.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenNullEmployerEntryIsPresent_FailsWithEntryIndex()
        {
            var result = _sut.Validate(null, Options((EmployerPrintEmployerOptions)null));

            result.Failed.Should().BeTrue();
            result.Failures.Should().ContainSingle("EmployerPrintCertificates:Employers:0 must not be empty");
        }

        [Test]
        public void Validate_WhenAccountIdAndEmployerNameAreDuplicated_Fails()
        {
            var result = _sut.Validate(null, Options(ValidEmployer(1, "Employer"), ValidEmployer(1, "Employer")));

            result.Failed.Should().BeTrue();
            result.Failures.Should().ContainSingle(f => f.Contains("AccountId") && f.Contains("duplicated"));
        }

        [Test]
        public void Validate_WhenDuplicateHasInvalidAccountId_DoesNotReportDuplicate()
        {
            var result = _sut.Validate(null, Options(ValidEmployer(0, "Employer"), ValidEmployer(0, "Employer")));

            result.Failures.Should().HaveCount(2);
            result.Failures.Should().OnlyContain(f => f.Contains("positive account id"));
        }

        [Test]
        public void Validate_WhenDuplicateDiffersOnlyByNameCase_Fails()
        {
            _sut.Validate(null, Options(ValidEmployer(1, "Employer"), ValidEmployer(1, "EMPLOYER"))).Failed.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenDuplicateDiffersOnlyBySurroundingWhitespace_Fails()
        {
            _sut.Validate(null, Options(ValidEmployer(1, "Employer"), ValidEmployer(1, " Employer "))).Failed.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenSameAccountIdHasDifferentEmployerNames_Succeeds()
        {
            _sut.Validate(null, Options(ValidEmployer(1, "Employer A"), ValidEmployer(1, "Employer B"))).Succeeded.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenSameEmployerNameHasDifferentAccountIds_Succeeds()
        {
            _sut.Validate(null, Options(ValidEmployer(1, "Employer"), ValidEmployer(2, "Employer"))).Succeeded.Should().BeTrue();
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void Validate_WhenEmployerNameIsMissing_Fails(string employerName)
        {
            var result = _sut.Validate(null, Options(ValidEmployer(1, employerName)));

            result.Failed.Should().BeTrue();
            result.Failures.Should().ContainSingle(f => f.Contains("EmployerName"));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Validate_WhenAccountIdIsNotPositive_Fails(long accountId)
        {
            var result = _sut.Validate(null, Options(ValidEmployer(accountId)));

            result.Failed.Should().BeTrue();
            result.Failures.Should().ContainSingle(f => f.Contains("positive account id"));
        }

        [Test]
        public void Validate_WhenAddressIsMissing_Fails()
        {
            var employer = ValidEmployer();
            employer.Address = null;

            _sut.Validate(null, Options(employer)).Failed.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenMultipleFieldsAreInvalid_ReturnsAllFailuresWithoutAddressValues()
        {
            var employer = new EmployerPrintEmployerOptions
            {
                AccountId = 0,
                EmployerName = " ",
                Address = new EmployerPrintAddressOptions
                {
                    ContactName = " ",
                    ContactOrganisation = null,
                    ContactAddLine1 = "\t",
                    ContactPostCode = ""
                }
            };

            var result = _sut.Validate(null, Options(employer));

            result.Failures.Should().HaveCount(6);
            result.Failures.Should().OnlyContain(f => !f.Contains("configured"));
            result.Failures.Should().NotContain(f => f.Contains("\t"));
        }

        [TestCase("ContactName")]
        [TestCase("ContactOrganisation")]
        [TestCase("ContactAddLine1")]
        [TestCase("ContactPostCode")]
        public void Validate_WhenMandatoryAddressFieldIsMissing_Fails(string field)
        {
            var employer = ValidEmployer();
            typeof(EmployerPrintAddressOptions).GetProperty(field).SetValue(employer.Address, " ");

            var result = _sut.Validate(null, Options(employer));

            result.Failed.Should().BeTrue();
            result.Failures.Should().ContainSingle(f => f.Contains(field));
        }

        [Test]
        public void Validate_WhenOptionalAddressLinesAreEmpty_Succeeds()
        {
            var employer = ValidEmployer();
            employer.Address.ContactAddLine2 = "";
            employer.Address.ContactAddLine3 = null;

            _sut.Validate(null, Options(employer)).Succeeded.Should().BeTrue();
        }
    }
}
