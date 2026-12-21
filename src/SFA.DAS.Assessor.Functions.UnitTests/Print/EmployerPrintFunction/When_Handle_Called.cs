using FluentAssertions;
using Moq;
using NServiceBus;
using NServiceBus.Testing;
using NUnit.Framework;
using SFA.DAS.Assessor.Functions.Domain.Print.Exceptions;
using SFA.DAS.Assessor.Functions.Domain.Print.Interfaces;
using SFA.DAS.AssessorService.Messages.Events;
using System;
using System.Threading.Tasks;

namespace SFA.DAS.Assessor.Functions.UnitTests.Print.EmployerPrintFunction
{
    public class When_Handle_Called
    {
        private Functions.Print.EmployerPrintFunction _sut;
        private Mock<IEmployerPrintCommand> _mockCommand;
        private TestableMessageHandlerContext _context;

        [SetUp]
        public void Arrange()
        {
            _mockCommand = new Mock<IEmployerPrintCommand>();
            _context = new TestableMessageHandlerContext { MessageId = "message-id" };

            _sut = new Functions.Print.EmployerPrintFunction(_mockCommand.Object);
        }

        [Test]
        public async Task Then_FirstDelivery_ExecutesCommandWithAttemptOne()
        {
            var message = new OutcomeRecordedEvent { CertificateId = Guid.NewGuid() };

            await _sut.Handle(message, _context);

            _mockCommand.Verify(c => c.Execute(message, "message-id", 1), Times.Once);
        }

        [Test]
        public async Task Then_DelayedRetry_ExecutesCommandWithIncrementedAttempt()
        {
            var message = new OutcomeRecordedEvent { CertificateId = Guid.NewGuid() };
            _context.MessageHeaders[Headers.DelayedRetries] = "2";

            await _sut.Handle(message, _context);

            _mockCommand.Verify(c => c.Execute(message, "message-id", 3), Times.Once);
        }

        [Test]
        public async Task Then_CommandFailure_IsNotSwallowed()
        {
            _mockCommand
                .Setup(c => c.Execute(It.IsAny<OutcomeRecordedEvent>(), It.IsAny<string>(), It.IsAny<int>()))
                .ThrowsAsync(new EmployerPrintPermanentFailureException(null));

            Func<Task> act = () => _sut.Handle(new OutcomeRecordedEvent(), _context);

            await act.Should().ThrowAsync<EmployerPrintPermanentFailureException>();
        }
    }
}
