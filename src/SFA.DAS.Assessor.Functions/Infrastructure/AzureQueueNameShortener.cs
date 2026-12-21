using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace SFA.DAS.Assessor.Functions.Infrastructure
{
    public static class AzureQueueNameShortener
    {
        private const int AzureServiceBusRuleNameMaxLength = 50;
        private const int ShortenedNameHashLength = 8;
        private const int ShortenedNameContextLength =
            AzureServiceBusRuleNameMaxLength - ShortenedNameHashLength - 1;

        /// <summary>
        /// Converts event names that are too long for Azure to a shorter, but legible, representation
        /// by removing the common namespace identifiers.
        /// e.g. SFA.DAS.CommitmentsV2.Messages.Events.ApprenticeshipCreatedEvent becomes
        /// CommitmentsV2.ApprenticeshipCreatedEvent
        /// </summary>
        public static string Shorten(Type eventType)
        {
            var ruleName = eventType.FullName
                ?? throw new ArgumentException("Could not find name of eventType");
            var importantName = ruleName.Replace("SFA.DAS.", "").Replace(".Messages.Events", "");

            if (importantName.Length <= AzureServiceBusRuleNameMaxLength)
                return importantName;

            var lastWord = Regex.Match(importantName, @"\b(\w+)$").Value;
            if (lastWord.Length > ShortenedNameContextLength)
                lastWord = lastWord[..ShortenedNameContextLength];

            var hash = SHA512.HashData(Encoding.Default.GetBytes(ruleName));
            var hashstr = BitConverter.ToString(hash).Replace("-", string.Empty);

            return $"{lastWord}.{hashstr[..ShortenedNameHashLength]}";
        }
    }
}
