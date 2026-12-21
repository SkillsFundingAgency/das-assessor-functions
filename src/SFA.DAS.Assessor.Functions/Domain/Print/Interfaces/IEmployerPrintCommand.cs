using SFA.DAS.AssessorService.Messages.Events;
using System.Threading.Tasks;

namespace SFA.DAS.Assessor.Functions.Domain.Print.Interfaces
{
    public interface IEmployerPrintCommand
    {
        Task Execute(OutcomeRecordedEvent message, string messageId, int attempt);
    }
}
