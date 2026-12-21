using NServiceBus;
using NServiceBus.Extensibility;
using NServiceBus.Transport;
using NUnit.Framework;
using SFA.DAS.Assessor.Functions.Domain.Print.Exceptions;
using SFA.DAS.Assessor.Functions.Infrastructure;
using System;
using System.Collections.Generic;
using System.Net;

namespace SFA.DAS.Assessor.Functions.UnitTests.Infrastructure
{
    public class EmployerPrintRecoverabilityPolicyTests
    {
        private const string ErrorQueue = "SFA.DAS.Assessor.Functions-error";

        private readonly RecoverabilityConfig _config = new RecoverabilityConfig(
            new ImmediateConfig(5),
            new DelayedConfig(3, TimeSpan.FromSeconds(10)),
            new FailedConfig(ErrorQueue, new HashSet<Type>()));

        [TestCase(0, 48, 72)]
        [TestCase(1, 240, 360)]
        [TestCase(2, 720, 1080)]
        public void Decide_WhenTechnicalFailure_SchedulesDelayedRetry(int retriesPerformed, int minSeconds, int maxSeconds)
        {
            var context = CreateErrorContext(
                new EmployerPrintTechnicalFailureException(HttpStatusCode.InternalServerError, new Exception()),
                retriesPerformed);

            var result = EmployerPrintRecoverabilityPolicy.Decide(_config, context);

            Assert.That(result, Is.TypeOf<DelayedRetry>());
            Assert.That(((DelayedRetry)result).Delay.TotalSeconds, Is.InRange((double)minSeconds, (double)maxSeconds));
        }

        [Test]
        public void Decide_WhenTechnicalFailureRetriesExhausted_MovesToErrorQueue()
        {
            var context = CreateErrorContext(
                new EmployerPrintTechnicalFailureException(HttpStatusCode.InternalServerError, new Exception()), 3);

            var result = EmployerPrintRecoverabilityPolicy.Decide(_config, context);

            Assert.That(result, Is.TypeOf<MoveToError>());
            Assert.That(((MoveToError)result).ErrorQueue, Is.EqualTo(ErrorQueue));
        }

        [Test]
        public void Decide_WhenPermanentFailure_MovesToErrorQueueWithoutRetry()
        {
            var context = CreateErrorContext(new EmployerPrintPermanentFailureException(HttpStatusCode.BadRequest), 0);

            var result = EmployerPrintRecoverabilityPolicy.Decide(_config, context);

            Assert.That(result, Is.TypeOf<MoveToError>());
            Assert.That(((MoveToError)result).ErrorQueue, Is.EqualTo(ErrorQueue));
        }

        [Test]
        public void Decide_WhenOtherFailure_UsesDefaultRecoverability()
        {
            var result = EmployerPrintRecoverabilityPolicy.Decide(_config, CreateErrorContext(new InvalidOperationException()));

            Assert.That(result, Is.TypeOf<ImmediateRetry>());
        }

        private static ErrorContext CreateErrorContext(Exception exception, int retriesPerformed = 0)
        {
            var headers = new Dictionary<string, string>();

            if (retriesPerformed > 0)
            {
                headers[Headers.DelayedRetries] = retriesPerformed.ToString();
            }

            return new ErrorContext(
                exception,
                headers,
                "message-id",
                ReadOnlyMemory<byte>.Empty,
                new TransportTransaction(),
                1,
                "receive-address",
                new ContextBag());
        }
    }
}
